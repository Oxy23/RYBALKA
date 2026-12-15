"""Pack textured GLBs for the native rasterizer; FSP1 page format."""
import argparse, io, json, struct
from pathlib import Path
import numpy as np
from PIL import Image

def matrix(n):
    if 'matrix' in n:return np.asarray(n['matrix']).reshape(4,4).T
    x,y,z,w=n.get('rotation',(0,0,0,1))
    a=np.eye(4)
    a[:3,:3]=np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],
        [2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])*n.get('scale',(1,1,1))
    a[:3,3]=n.get('translation',(0,0,0))
    return a

def read(path,i):
    b=path.read_bytes()
    sig,ver,n,csize,kind=struct.unpack_from('<4sIIII',b)
    assert (sig,ver,n,kind)==(b'glTF',2,len(b),0x4e4f534a)
    m=json.loads(b[20:20+csize]); off=28+csize
    axis=np.array([1,-1,-1])
    def view(i):
        d=m['bufferViews'][i];assert d['buffer']==0
        return d,off+d.get('byteOffset',0)
    def data(i):
        a=m['accessors'][i];d,st=view(a['bufferView']);k={'SCALAR':1,'VEC2':2,'VEC3':3}[a['type']]
        typ=np.dtype({5126:'<f4',5121:'u1',5123:'<u2',5125:'<u4'}[a['componentType']])
        return np.ndarray((a['count'],k),typ,b,st+a.get('byteOffset',0),strides=(d.get('byteStride',k*typ.itemsize),typ.itemsize))
    pieces={}
    def walk(k,world):
        n=m['nodes'][k];world=world@matrix(n)
        if 'mesh' in n:
            for p in m['meshes'][n['mesh']]['primitives']:
                assert p.get('mode',4)==4
                a=p['attributes']
                pos=(data(a['POSITION'])@world[:3,:3].T+world[:3,3])*axis
                nor=(data(a['NORMAL'])@np.linalg.inv(world[:3,:3]))*axis
                nor/=np.maximum(np.linalg.norm(nor,axis=1,keepdims=True),1e-10)
                uv=data(a['TEXCOORD_0'])
                tex=m['materials'][p['material']]['pbrMetallicRoughness']['baseColorTexture']['index']
                im=m['textures'][tex]['source']
                ind=data(p['indices']).reshape(-1).astype(np.int32)
                if np.linalg.det(world[:3,:3])<0:ind=ind.reshape(-1,3)[:,[0,2,1]].ravel()
                assert np.max(ind)<len(pos) and len(ind)%3==0
                pieces.setdefault(im,[]).append((pos,nor,uv,ind))
        for child in n.get('children',[]):walk(child,world)
    for k in m['scenes'][m.get('scene',0)]['nodes']:walk(k,np.eye(4))
    q=np.concatenate([part[0] for group in pieces.values() for part in group])
    lo,hi=np.min(q[:,0]),np.max(q[:,0]); length=hi-lo
    assert length>0 and np.isfinite(q).all() and len(pieces)<=16
    tip=q[q[:,0] < lo+length*.023]
    y=np.median(tip[:,1])/length
    if i==5:y=np.quantile(tip[:,1],.72)/length
    x=0.
    if i==145:x=.083;y=np.quantile(q[:,1],.88)/length
    record=bytearray(struct.pack('<Bfff',len(pieces),x,y,0.0))
    tris=0
    for im,parts in pieces.items():
        idx=[];packed=[];start=0
        for pos,nor,uv,ind in parts:
            pos[:,0]-=lo;pos/=length
            assert np.isfinite(nor).all() and np.isfinite(uv).all()
            packed.append(np.column_stack((pos,nor,uv)).astype('<f4'))
            idx.append(ind+start);start+=len(pos)
        verts=np.concatenate(packed);inds=np.concatenate(idx)
        assert len(verts)<=65535 and len(inds)<=65535 and inds.max()<len(verts)
        d,s=view(m['images'][im]['bufferView'])
        img=Image.open(io.BytesIO(b[s:s+d['byteLength']])).convert('RGB')
        if max(img.size)>1024:img.thumbnail((1024,1024),Image.Resampling.LANCZOS)
        assert min(img.size)>4
        f=io.BytesIO();img.save(f,'JPEG',quality=92,optimize=True,subsampling=0)
        jpeg=f.getvalue()
        record+=struct.pack('<HHi',len(verts),len(inds),len(jpeg))
        record+=verts.tobytes()+inds.astype('<u2').tobytes()+jpeg
        tris+=len(inds)//3
    return record,tris

def verify(raw,counts):
    assert raw[:4]==b'FSP1'
    offs=struct.unpack_from('<16i',raw,4)
    assert offs[0]==68
    for p,end,n in zip(offs,(*offs[1:],len(raw)),counts):
        count,x,y,z=struct.unpack_from('<Bfff',raw,p);p+=13;total=0
        assert 0<=x<.3 and abs(y)<.5 and z==0.0 and 1<=count<=16
        for _ in range(count):
            vn,in_,jlen=struct.unpack_from('<HHi',raw,p);p+=8
            v=np.frombuffer(raw,'<f4',vn*8,p).reshape(vn,8);p+=vn*32
            ix=np.frombuffer(raw,'<u2',in_,p);p+=in_*2
            assert v[:,0].min()>=-1e-6 and v[:,0].max()<=1.00001
            assert np.min(v[:,6:])>=-.002 and np.max(v[:,6:])<1.002
            assert np.isfinite(v).all() and ix.max()<vn and len(ix)%3==0
            with Image.open(io.BytesIO(raw[p:p+jlen])) as im:
                assert im.format=='JPEG' and 4<min(im.size)<=max(im.size)<=1024
                im.verify()
            p+=jlen;total+=in_//3
        assert p==end and total==n

def main():
    a=argparse.ArgumentParser()
    a.add_argument('--source',type=Path,required=True)
    a.add_argument('--output',type=Path,default=Path(__file__).resolve().parents[1]/'art')
    k=a.parse_args();k.output.mkdir(parents=True,exist_ok=True)
    manifest=json.loads((k.source/'manifest.json').read_text())
    for page in range(10):
        offs=[];raw=bytearray();counts=[]
        for i in range(page*16,(page+1)*16):
            rec,tris=read(k.source/f'Fish_{i:03}.glb',i)
            assert manifest[i]['id']==i and manifest[i]['triangles']==tris
            offs.append(len(raw)+68);raw+=rec;counts.append(tris)
        packed=b'FSP1'+struct.pack('<16i',*offs)+raw
        verify(packed,counts)
        path=k.output/f'fish-model-{page:02}.dat';path.write_bytes(packed)
        print(path.name,len(packed),'bytes;',sum(counts),'triangles')
if __name__=='__main__':main()
