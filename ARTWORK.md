# Графика

Встроенный ImageGen. Изображения в папке art. Прозрачный фон включён для рыб.

## Карточки наживки

Геометрия предметов рисуется в игре и одинакова для магазина, рюкзака и сборки. В `BaitNaturalArt.cs` для 16 червей заданы свои изгибы, утолщения, сегменты и световые блики. Мотыль, опарыши, кастер, морской пескожил, щупальце кальмара, мидия и креветки имеют отдельные силуэты. Остальные семейства описаны в `BaitPortraits.cs`. Счётчик запаса не входит в изображение предмета и обновляется независимо от миниатюры. Тест сравнивает монохромные силуэты и цветные изображения 253 наживок и приманок и 36 моделей зимних снастей.

## Кинематографические сцены №03 / №08

* `water-cinema-0.jpg`: открытая вода Соснового озера, рассвет с низкой точки на берегу, ветви слева и отражения прозрачной воды.
* `water-frozen-0.jpg` … `water-frozen-8.jpg`: девять независимых панорам ImageGen 1672 × 941, с характерным берегом и настоящим снежно-ледовым передним планом. На панорамах нет экипировки и интерфейса.
* `FishingHands3D.cs`, `FishingTackle3D.cs`, `RodModel3D.cs`: трёхмерная геометрия кистей, рукавов и снастей. Деформация пальцев и бланка применяется к вершинам, а положение кисти при подмотке вычисляется от оси реальной подвижной ручки.
* `FishingWorldModels3D.cs`: геометрия рыбы и ледобура; контур рыбы меняется от вида, плавники и хвост двигаются в трёх измерениях.
* `View3D.cs`: перспективная проекция, буфер глубины, отдельное освещение материалов и отрисовка лески по пространственной кривой.
* `fish.png`, `fish1.png` … `fish9.png`: десять атласов для статичных карточек из 16 рыб каждый, с прозрачностью, прежним порядком ячеек и неизменными идентификаторами видов.
* `fish-skin-0.jpg` … `fish-skin-9.jpg`: 160 карт цвета для боковой поверхности объёмных рыб. Для окуня, щуки, судака и леща чешуя взята из выбранного референса №08, отдельно от плавников и фона. Остальные виды используют обработанные изображения своих видов из каталога. Это UV-материал на поверхности модели, а не плоский рисунок: глаза, челюсти, жабры, плавники и хвост остаются отдельной или подвижной геометрией. Материал высокого качества используется около камеры.
* `hole-ice.png`: прозрачный передний план из мокрой ледяной крошки и воды. Лунка не нарисована в фоне и совпадает с видимым концом лески.
* `ice-sounder.png`: прозрачный корпус прибора в инее с подставкой, без запечённого изображения экрана. LCD и его график выводятся программно.

Старые фоновые атласы ниже оставлены как резерв. Погодные эффекты и механика рыбалки используют игровые данные, а не запечённые линии из концептов.

## lake.png

Create one single 16:9 horizontal landscape 2x2 GAME BACKGROUND ATLAS, four equal full-bleed quadrants touching EXACTLY at x=50%, y=50%, NO borders, NO gaps, NO typography. High resolution 3072x1728 if possible. Each of the four widescreen rectangles depicts the same serene Russian Karelian forest lake from exactly the same vantage in a different season. Beautiful professional indie fishing game art direction: rich vibrant handcrafted PIXEL ART landscape, clean precise clusters of small square pixels, gorgeous light, hand-picked color ramps, atmospheric depth, tranquil cozy adventure. No players or characters or UI. Each quadrant must be individually usable as a full screen game.
Layout INSIDE each quadrant: upper 25% luminous sky with sculpted sunlit clouds, distant layers of cool towering pine-covered alpine mountains and peaks, a distant far bank tree line of conifer forest and birch, one tiny charming amber-lit timber lodge with a red gable roof and chimney nestled among trees on the RIGHT far shore, little rocky coves. IMPORTANT: far shoreline at 42 percent from top of each panel, entire LOWER 58 percent is expansive open clear lake water, long reflections of mountains and peach clouds, luminous aqua turning deep dark blue teal toward bottom, tiny shining horizontal dashes of ripples, smooth enough to play a fishing game on. Frame leftmost and rightmost edges with dark near pine boughs and just the very bottom corners with reeds and wildflowers. Keep entire lower middle open flat water. NO DOCK, NO boats, NO people, NO fishing gear, NO text. 
Top LEFT: beautiful April spring morning, soft pastel blush sky, pink blossom trees, bright young mint green leaves, snow still on mountain peaks, turquoise lake.
Top RIGHT: beautiful midsummer, lush deep emerald forest and bright green birch, bright blue sky with large piled creamy white clouds catching golden sunbeams and radiantly blue teal lake.
Bottom LEFT: glorious autumn sunrise, glowing orange maple trees, red and fiery yellow birch, mellow golden low sun over the mountains, apricot sky with purple clouds, contrasting dark teal water with rich golden reflections.
Bottom RIGHT: magical WINTER, rosy lavender pastel light on snowy alpine peaks and snow-laden pines, lake completely frozen over with flat glossy pale blue ice sheet with sparse little snow streaks, warm cabin lights. 
4 equally sized pixel art widescreen scenes. No dividers, no labels, no lettering anywhere.

## fish.png

Game art spritesheet of 16 different European freshwater fish species. Landscape wide 3:2 transparent canvas. EXACT uniform 4 columns by 4 rows grid, exactly 16 fish, distributed at even spacing. ALL INDIVIDUAL SPRITES ARE ISOLATED, fully contained inside their equal width and height cell without touching the cell edges. No gridlines or dividers, no labels. Side on profile view, ALL facing LEFT, horizontal, elegant realistic anatomies. Hand drawn 16-bit pixel art in the style of a gorgeous cozy detailed indie fishing RPG. Clear dark navy outlines, bright little highlights, expressive glossy eyes, colorful shading of reflective scales, pixel clusters. NO extra graphics. Transparent background. All fish are roughly the SAME width from nose to tail with plenty of empty transparent margin all around. Row 1: a silver common roach with orange fins; a deep bodied golden crucian carp; a blue pearl silver slender bleak; a bronze deep-bodied bream. Row 2: green perch black vertical stripes, orange fins; a long green northern pike with yellow spots and duckbill; golden brown zander with double spiny fins; large scaled golden common carp. Row 3: rainbow trout with pink stripe and black spots; dark blue gray wels catfish with long whiskers; greenish olive tench; silvery chub with reddish lower fins. Row 4: a brown mottled burbot, a beautiful purple fin grayling with sail dorsal, a bright copper brown trout with red spots, a silver blue elongated asp. No text, no padding between grid cells other than transparent empty space.

## hole.png

Single 16:9 winter ice fishing video game backdrop, a first-person view LOOKING DOWN from the fisherman's own eyes at a single dark oval drilled ice fishing HOLE in a frozen lake, center of the hole at exactly 50% from left, 62% down from top, width of hole 24% of canvas, height 18% of canvas. Surround hole with chunky rough ring of sparkling white wet ice shavings and slush. Deep dark navy and teal water inside hole. Whole image is detailed glossy frozen pale blue ice texture with irregular scattered patches of soft fresh white snow, scattered little ice crystals and a few fine cracks, ice surface catches warm peach sunrise highlights from top left and beautiful deep blue shadows. In just the far upper edge a tiny hint of a snowy pine forest far away out of focus in golden sunrise. Very beautiful professional detailed 16-bit pixel art game illustration with crisp precise pixel clusters, luminous golden sun bouncing off serene blue and lavender ice. Nothing in foreground, no rod, no people, no boots, no hands, no equipment, no extra holes, no text, no interface, no lettering.

## scene1.png

Create one single 16:9 horizontal landscape 2x2 GAME BACKGROUND ATLAS, four equal full-bleed quadrants touching EXACTLY at x=50%, y=50%, NO borders, NO gaps, NO typography. High resolution 3072x1728 if possible. Each of the four widescreen rectangles depicts the SAME scene from exactly the same vantage in a different season. Beautiful professional indie fishing game art direction: rich vibrant handcrafted PIXEL ART landscape, clean precise clusters of small square pixels, gorgeous light, hand-picked color ramps, atmospheric depth, tranquil cozy adventure. No players or characters or UI. Each quadrant must be individually usable as a full screen game.
SCENE: Wide slow lowland RUSSIAN river meandering from left to right with a charming old wooden windmill on a distant rise on the right, willow trees, open meadows and golden reeds, no mountains. 
Layout INSIDE each quadrant: upper 25% luminous sky with sculpted sunlit clouds. IMPORTANT: far shoreline at 42 percent from top of each panel, entire LOWER 58 percent is expansive open clear water, long reflections and peach clouds, luminous aqua turning deep dark blue teal toward bottom, tiny shining horizontal dashes of ripples, smooth enough to play a fishing game on. Frame leftmost and rightmost edges a little. Keep entire lower middle open flat water. NO DOCK, NO people, NO fishing gear, NO text. 
Top LEFT: beautiful April spring morning, soft pastel blush sky, bright young mint green leaves, turquoise water.
Top RIGHT: beautiful midsummer, lush deep emerald, bright blue sky with large piled creamy white clouds catching golden sunbeams and radiantly blue teal water.
Bottom LEFT: glorious autumn sunrise, glowing fiery yellow leaves, mellow golden low sun, apricot sky with purple clouds, contrasting dark teal water with rich golden reflections.
Bottom RIGHT: magical WINTER, rosy lavender pastel light on snowy shore, water completely frozen over with flat glossy pale blue ice sheet with sparse little snow streaks. 
4 equally sized pixel art widescreen scenes. No dividers, no labels, no lettering anywhere.

## scene2.png

Create one single 16:9 horizontal landscape 2x2 GAME BACKGROUND ATLAS, four equal full-bleed quadrants touching EXACTLY at x=50%, y=50%, NO borders, NO gaps, NO typography. High resolution 3072x1728 if possible. Each of the four widescreen rectangles depicts the SAME scene from exactly the same vantage in a different season. Beautiful professional indie fishing game art direction: rich vibrant handcrafted PIXEL ART landscape, clean precise clusters of small square pixels, gorgeous light, hand-picked color ramps, atmospheric depth, tranquil cozy adventure. No players or characters or UI. Each quadrant must be individually usable as a full screen game.
SCENE: WILD NORTHERN TAIGA rapid broad mountain river with a sparkling white waterfall on the far left, dark jagged stone cliffs, pine trees, and a high snowcapped peak on the right. Fishing pool in foreground. 
Layout INSIDE each quadrant: upper 25% luminous sky with sculpted sunlit clouds. IMPORTANT: far shoreline at 42 percent from top of each panel, entire LOWER 58 percent is expansive open clear water, long reflections and peach clouds, luminous aqua turning deep dark blue teal toward bottom, tiny shining horizontal dashes of ripples, smooth enough to play a fishing game on. Frame leftmost and rightmost edges a little. Keep entire lower middle open flat water. NO DOCK, NO people, NO fishing gear, NO text. 
Top LEFT: beautiful April spring morning, soft pastel blush sky, bright young mint green leaves, turquoise water.
Top RIGHT: beautiful midsummer, lush deep emerald, bright blue sky with large piled creamy white clouds catching golden sunbeams and radiantly blue teal water.
Bottom LEFT: glorious autumn sunrise, glowing fiery yellow leaves, mellow golden low sun, apricot sky with purple clouds, contrasting dark teal water with rich golden reflections.
Bottom RIGHT: magical WINTER, rosy lavender pastel light on snowy shore, water completely frozen over with flat glossy pale blue ice sheet with sparse little snow streaks. 
4 equally sized pixel art widescreen scenes. No dividers, no labels, no lettering anywhere.

## scene3.png

Create one single 16:9 horizontal landscape 2x2 GAME BACKGROUND ATLAS, four equal full-bleed quadrants touching EXACTLY at x=50%, y=50%, NO borders, NO gaps, NO typography. High resolution 3072x1728 if possible. Each of the four widescreen rectangles depicts the SAME scene from exactly the same vantage in a different season. Beautiful professional indie fishing game art direction: rich vibrant handcrafted PIXEL ART landscape, clean precise clusters of small square pixels, gorgeous light, hand-picked color ramps, atmospheric depth, tranquil cozy adventure. No players or characters or UI. Each quadrant must be individually usable as a full screen game.
SCENE: Remote SHALLOW marshland fishing pond in a birch forest. White birch trunks, magnificent weeping willow tree on right, lots of lily pads and little white water lilies at edges, old timber rowboat on distant bank. 
Layout INSIDE each quadrant: upper 25% luminous sky with sculpted sunlit clouds. IMPORTANT: far shoreline at 42 percent from top of each panel, entire LOWER 58 percent is expansive open clear water, long reflections and peach clouds, luminous aqua turning deep dark blue teal toward bottom, tiny shining horizontal dashes of ripples, smooth enough to play a fishing game on. Frame leftmost and rightmost edges a little. Keep entire lower middle open flat water. NO DOCK, NO people, NO fishing gear, NO text. 
Top LEFT: beautiful April spring morning, soft pastel blush sky, bright young mint green leaves, turquoise water.
Top RIGHT: beautiful midsummer, lush deep emerald, bright blue sky with large piled creamy white clouds catching golden sunbeams and radiantly blue teal water.
Bottom LEFT: glorious autumn sunrise, glowing fiery yellow leaves, mellow golden low sun, apricot sky with purple clouds, contrasting dark teal water with rich golden reflections.
Bottom RIGHT: magical WINTER, rosy lavender pastel light on snowy shore, water completely frozen over with flat glossy pale blue ice sheet with sparse little snow streaks. 
4 equally sized pixel art widescreen scenes. No dividers, no labels, no lettering anywhere.

## scene4.png

Create one single 16:9 horizontal landscape 2x2 GAME BACKGROUND ATLAS, four equal full-bleed quadrants touching EXACTLY at x=50%, y=50%, NO borders, NO gaps, NO typography. High resolution 3072x1728 if possible. Each of the four widescreen rectangles depicts the SAME scene from exactly the same vantage in a different season. Beautiful professional indie fishing game art direction: rich vibrant handcrafted PIXEL ART landscape, clean precise clusters of small square pixels, gorgeous light, hand-picked color ramps, atmospheric depth, tranquil cozy adventure. No players or characters or UI. Each quadrant must be individually usable as a full screen game.
SCENE: Expansive deep-blue MAN-MADE freshwater reservoir, distant dramatic grand concrete hydroelectric dam with arches centered on the horizon, forested hills, one distant small white sailboat in warm seasons. 
Layout INSIDE each quadrant: upper 25% luminous sky with sculpted sunlit clouds. IMPORTANT: far shoreline at 42 percent from top of each panel, entire LOWER 58 percent is expansive open clear water, long reflections and peach clouds, luminous aqua turning deep dark blue teal toward bottom, tiny shining horizontal dashes of ripples, smooth enough to play a fishing game on. Frame leftmost and rightmost edges a little. Keep entire lower middle open flat water. NO DOCK, NO people, NO fishing gear, NO text. 
Top LEFT: beautiful April spring morning, soft pastel blush sky, bright young mint green leaves, turquoise water.
Top RIGHT: beautiful midsummer, lush deep emerald, bright blue sky with large piled creamy white clouds catching golden sunbeams and radiantly blue teal water.
Bottom LEFT: glorious autumn sunrise, glowing fiery yellow leaves, mellow golden low sun, apricot sky with purple clouds, contrasting dark teal water with rich golden reflections.
Bottom RIGHT: magical WINTER, rosy lavender pastel light on snowy shore, water completely frozen over with flat glossy pale blue ice sheet with sparse little snow streaks. 
4 equally sized pixel art widescreen scenes. No dividers, no labels, no lettering anywhere.

## scene5.png

Create one single 16:9 horizontal landscape 2x2 GAME BACKGROUND ATLAS, four equal full-bleed quadrants touching EXACTLY at x=50%, y=50%, NO borders, NO gaps, NO typography. High resolution 3072x1728 if possible. Each of the four widescreen rectangles depicts the SAME scene from exactly the same vantage in a different season. Beautiful professional indie fishing game art direction: rich vibrant handcrafted PIXEL ART landscape, clean precise clusters of small square pixels, gorgeous light, hand-picked color ramps, atmospheric depth, tranquil cozy adventure. No players or characters or UI. Each quadrant must be individually usable as a full screen game.
SCENE: A dreamy secluded Volga river delta, flat channels between golden reed islands, flock of cranes, a small traditional red fishing hut on stilts with nets on right, pink lotuses at the corners in summer, no mountains. 
Layout INSIDE each quadrant: upper 25% luminous sky with sculpted sunlit clouds. IMPORTANT: far shoreline at 42 percent from top of each panel, entire LOWER 58 percent is expansive open clear water, long reflections and peach clouds, luminous aqua turning deep dark blue teal toward bottom, tiny shining horizontal dashes of ripples, smooth enough to play a fishing game on. Frame leftmost and rightmost edges a little. Keep entire lower middle open flat water. NO DOCK, NO people, NO fishing gear, NO text. 
Top LEFT: beautiful April spring morning, soft pastel blush sky, bright young mint green leaves, turquoise water.
Top RIGHT: beautiful midsummer, lush deep emerald, bright blue sky with large piled creamy white clouds catching golden sunbeams and radiantly blue teal water.
Bottom LEFT: glorious autumn sunrise, glowing fiery yellow leaves, mellow golden low sun, apricot sky with purple clouds, contrasting dark teal water with rich golden reflections.
Bottom RIGHT: magical WINTER, rosy lavender pastel light on snowy shore, water completely frozen over with flat glossy pale blue ice sheet with sparse little snow streaks. 
4 equally sized pixel art widescreen scenes. No dividers, no labels, no lettering anywhere.

## scene6.png

Create one single 16:9 horizontal landscape 2x2 GAME BACKGROUND ATLAS, four equal full-bleed quadrants touching EXACTLY at x=50%, y=50%, NO borders, NO gaps, NO typography. High resolution 3072x1728 if possible. Each of the four widescreen rectangles depicts the SAME scene from exactly the same vantage in a different season. Beautiful professional indie fishing game art direction: rich vibrant handcrafted PIXEL ART landscape, clean precise clusters of small square pixels, gorgeous light, hand-picked color ramps, atmospheric depth, tranquil cozy adventure. No players or characters or UI. Each quadrant must be individually usable as a full screen game.
SCENE: Wide CITY RIVER in historic Saint Petersburg. beautiful warm pastel waterfront of 18th century Russian townhouses, golden dome, old masonry arched bridge spanning the water on right, lanterns at both edges, sparkling reflections. 
Layout INSIDE each quadrant: upper 25% luminous sky with sculpted sunlit clouds. IMPORTANT: far shoreline at 42 percent from top of each panel, entire LOWER 58 percent is expansive open clear water, long reflections and peach clouds, luminous aqua turning deep dark blue teal toward bottom, tiny shining horizontal dashes of ripples, smooth enough to play a fishing game on. Frame leftmost and rightmost edges a little. Keep entire lower middle open flat water. NO DOCK, NO people, NO fishing gear, NO text. 
Top LEFT: beautiful April spring morning, soft pastel blush sky, bright young mint green leaves, turquoise water.
Top RIGHT: beautiful midsummer, lush deep emerald, bright blue sky with large piled creamy white clouds catching golden sunbeams and radiantly blue teal water.
Bottom LEFT: glorious autumn sunrise, glowing fiery yellow leaves, mellow golden low sun, apricot sky with purple clouds, contrasting dark teal water with rich golden reflections.
Bottom RIGHT: magical WINTER, rosy lavender pastel light on snowy shore, water completely frozen over with flat glossy pale blue ice sheet with sparse little snow streaks. 
4 equally sized pixel art widescreen scenes. No dividers, no labels, no lettering anywhere.

## scene7.png

Create one single 16:9 horizontal landscape 2x2 GAME BACKGROUND ATLAS, four equal full-bleed quadrants touching EXACTLY at x=50%, y=50%, NO borders, NO gaps, NO typography. High resolution 3072x1728 if possible. Each of the four widescreen rectangles depicts the SAME scene from exactly the same vantage in a different season. Beautiful professional indie fishing game art direction: rich vibrant handcrafted PIXEL ART landscape, clean precise clusters of small square pixels, gorgeous light, hand-picked color ramps, atmospheric depth, tranquil cozy adventure. No players or characters or UI. Each quadrant must be individually usable as a full screen game.
SCENE: Beautiful very deep and vast lake Baikal with distinctive sacred Shaman rock twin marble crags on right side of far shore, windswept larches, panoramic distant soft hazy mountains, luminous clear sapphire turquoise water, cracked glass blue ice in winter. 
Layout INSIDE each quadrant: upper 25% luminous sky with sculpted sunlit clouds. IMPORTANT: far shoreline at 42 percent from top of each panel, entire LOWER 58 percent is expansive open clear water, long reflections and peach clouds, luminous aqua turning deep dark blue teal toward bottom, tiny shining horizontal dashes of ripples, smooth enough to play a fishing game on. Frame leftmost and rightmost edges a little. Keep entire lower middle open flat water. NO DOCK, NO people, NO fishing gear, NO text. 
Top LEFT: beautiful April spring morning, soft pastel blush sky, bright young mint green leaves, turquoise water.
Top RIGHT: beautiful midsummer, lush deep emerald, bright blue sky with large piled creamy white clouds catching golden sunbeams and radiantly blue teal water.
Bottom LEFT: glorious autumn sunrise, glowing fiery yellow leaves, mellow golden low sun, apricot sky with purple clouds, contrasting dark teal water with rich golden reflections.
Bottom RIGHT: magical WINTER, rosy lavender pastel light on snowy shore, water completely frozen over with flat glossy pale blue ice sheet with sparse little snow streaks. 
4 equally sized pixel art widescreen scenes. No dividers, no labels, no lettering anywhere.

## scene8.png

Create one single 16:9 horizontal landscape 2x2 GAME BACKGROUND ATLAS, four equal full-bleed quadrants touching EXACTLY at x=50%, y=50%, NO borders, NO gaps, NO typography. High resolution 3072x1728 if possible. Each of the four widescreen rectangles depicts the SAME scene from exactly the same vantage in a different season. Beautiful professional indie fishing game art direction: rich vibrant handcrafted PIXEL ART landscape, clean precise clusters of small square pixels, gorgeous light, hand-picked color ramps, atmospheric depth, tranquil cozy adventure. No players or characters or UI. Each quadrant must be individually usable as a full screen game.
SCENE: Wild Siberian river wide and slow with gigantic towering dramatic red stratified stone pillars and forests of larch on the far shore (Lena Pillars), warm low sunlight. 
Layout INSIDE each quadrant: upper 25% luminous sky with sculpted sunlit clouds. IMPORTANT: far shoreline at 42 percent from top of each panel, entire LOWER 58 percent is expansive open clear water, long reflections and peach clouds, luminous aqua turning deep dark blue teal toward bottom, tiny shining horizontal dashes of ripples, smooth enough to play a fishing game on. Frame leftmost and rightmost edges a little. Keep entire lower middle open flat water. NO DOCK, NO people, NO fishing gear, NO text. 
Top LEFT: beautiful April spring morning, soft pastel blush sky, bright young mint green leaves, turquoise water.
Top RIGHT: beautiful midsummer, lush deep emerald, bright blue sky with large piled creamy white clouds catching golden sunbeams and radiantly blue teal water.
Bottom LEFT: glorious autumn sunrise, glowing fiery yellow leaves, mellow golden low sun, apricot sky with purple clouds, contrasting dark teal water with rich golden reflections.
Bottom RIGHT: magical WINTER, rosy lavender pastel light on snowy shore, water completely frozen over with flat glossy pale blue ice sheet with sparse little snow streaks. 
4 equally sized pixel art widescreen scenes. No dividers, no labels, no lettering anywhere.

## scene9.png

Create one single 16:9 horizontal landscape 2x2 GAME BACKGROUND ATLAS, four equal full-bleed quadrants touching EXACTLY at x=50%, y=50%, NO borders, NO gaps, NO typography. High resolution 3072x1728 if possible. Each of the four widescreen rectangles depicts the SAME scene from exactly the same vantage in a different season. Beautiful professional indie fishing game art direction: rich vibrant handcrafted PIXEL ART landscape, clean precise clusters of small square pixels, gorgeous light, hand-picked color ramps, atmospheric depth, tranquil cozy adventure. No players or characters or UI. Each quadrant must be individually usable as a full screen game.
SCENE: A beautiful rocky northern Norwegian fjord OCEAN harbor. Big iconic red and white striped lighthouse on the right, bright red cabins, volcanic coastal cliffs and deep sea horizon with gulls and a small white trawler on left. Sea is OPEN WATER even in winter, never freezes.. 
Layout INSIDE each quadrant: upper 25% luminous sky with sculpted sunlit clouds. IMPORTANT: far shoreline at 42 percent from top of each panel, entire LOWER 58 percent is expansive open clear water, long reflections and peach clouds, luminous aqua turning deep dark blue teal toward bottom, tiny shining horizontal dashes of ripples, smooth enough to play a fishing game on. Frame leftmost and rightmost edges a little. Keep entire lower middle open flat water. NO DOCK, NO people, NO fishing gear, NO text. 
Top LEFT: beautiful April spring morning, soft pastel blush sky, bright young mint green leaves, turquoise water.
Top RIGHT: beautiful midsummer, lush deep emerald, bright blue sky with large piled creamy white clouds catching golden sunbeams and radiantly blue teal water.
Bottom LEFT: glorious autumn sunrise, glowing fiery yellow leaves, mellow golden low sun, apricot sky with purple clouds, contrasting dark teal water with rich golden reflections.
Bottom RIGHT: magical WINTER, rosy lavender pastel light on snowy shore, dark blue open sea waves, lighthouse glowing. 
4 equally sized pixel art widescreen scenes. No dividers, no labels, no lettering anywhere.

## fish1.png

Game art spritesheet of 16 different fish species. Landscape wide 3:2 transparent canvas. EXACT uniform 4 columns by 4 rows grid, exactly 16 fish, distributed at even spacing. ALL INDIVIDUAL SPRITES ARE ISOLATED, fully contained inside their equal width and height cell without touching the cell edges. No gridlines or dividers, no labels. Side on profile view, ALL facing LEFT, horizontal, elegant realistic anatomies. Hand drawn 16-bit pixel art in the style of a gorgeous cozy detailed indie fishing RPG. Clear dark navy outlines, bright little highlights, expressive glossy eyes, colorful shading of reflective scales, pixel clusters. NO extra graphics. Transparent background. All fish are roughly the SAME width from nose to tail with plenty of empty transparent margin all around. Row 1: silver bream, white-eye bream, blue bream, sabrefish. Row 2: redfin rudd, golden ide, dace, bitterling. Row 3: gudgeon, ruffe, stone loach, weatherfish. Row 4: European eel, spined loach, bleak spirlin, round goby. No text, no padding between grid cells other than transparent empty space. No watermark, no characters.

## fish2.png

Game art spritesheet of 16 different fish species. Landscape wide 3:2 transparent canvas. EXACT uniform 4 columns by 4 rows grid, exactly 16 fish, distributed at even spacing. ALL INDIVIDUAL SPRITES ARE ISOLATED, fully contained inside their equal width and height cell without touching the cell edges. No gridlines or dividers, no labels. Side on profile view, ALL facing LEFT, horizontal, elegant realistic anatomies. Hand drawn 16-bit pixel art in the style of a gorgeous cozy detailed indie fishing RPG. Clear dark navy outlines, bright little highlights, expressive glossy eyes, colorful shading of reflective scales, pixel clusters. NO extra graphics. Transparent background. All fish are roughly the SAME width from nose to tail with plenty of empty transparent margin all around. Row 1: silver crucian carp, wild carp, grass carp, silver carp. Row 2: bighead carp, black carp, black buffalo carp, largemouth buffalo carp. Row 3: sunbleak, rotan sleeper, nine-spined stickleback, pumpkinseed sunfish. Row 4: largemouth bass, smallmouth bass, black crappie, brown bullhead catfish. No text, no padding between grid cells other than transparent empty space. No watermark, no characters.

## fish3.png

Game art spritesheet of 16 different fish species. Landscape wide 3:2 transparent canvas. EXACT uniform 4 columns by 4 rows grid, exactly 16 fish, distributed at even spacing. ALL INDIVIDUAL SPRITES ARE ISOLATED, fully contained inside their equal width and height cell without touching the cell edges. No gridlines or dividers, no labels. Side on profile view, ALL facing LEFT, horizontal, elegant realistic anatomies. Hand drawn 16-bit pixel art in the style of a gorgeous cozy detailed indie fishing RPG. Clear dark navy outlines, bright little highlights, expressive glossy eyes, colorful shading of reflective scales, pixel clusters. NO extra graphics. Transparent background. All fish are roughly the SAME width from nose to tail with plenty of empty transparent margin all around. Row 1: Atlantic salmon, pink salmon, chum salmon, sockeye salmon. Row 2: coho salmon, chinook salmon, Siberian taimen salmon, lenok. Row 3: Arctic char, brook trout, Dolly Varden char, lake char. Row 4: Siberian grayling, Arctic grayling, whitefish, vendace. No text, no padding between grid cells other than transparent empty space. No watermark, no characters.

## fish4.png

Game art spritesheet of 16 different fish species. Landscape wide 3:2 transparent canvas. EXACT uniform 4 columns by 4 rows grid, exactly 16 fish, distributed at even spacing. ALL INDIVIDUAL SPRITES ARE ISOLATED, fully contained inside their equal width and height cell without touching the cell edges. No gridlines or dividers, no labels. Side on profile view, ALL facing LEFT, horizontal, elegant realistic anatomies. Hand drawn 16-bit pixel art in the style of a gorgeous cozy detailed indie fishing RPG. Clear dark navy outlines, bright little highlights, expressive glossy eyes, colorful shading of reflective scales, pixel clusters. NO extra graphics. Transparent background. All fish are roughly the SAME width from nose to tail with plenty of empty transparent margin all around. Row 1: Baikal omul, peled whitefish, broad whitefish, muksun. Row 2: inconnu sheefish, least cisco, humpback whitefish, Arctic cisco. Row 3: European smelt, Asian smelt, Baikal oilfish golomyanka, Baikal sculpin. Row 4: yellowfin Baikal sculpin, bighead sculpin, three-spined stickleback, Eurasian minnow. No text, no padding between grid cells other than transparent empty space. No watermark, no characters.

## fish5.png

Game art spritesheet of 16 different fish species. Landscape wide 3:2 transparent canvas. EXACT uniform 4 columns by 4 rows grid, exactly 16 fish, distributed at even spacing. ALL INDIVIDUAL SPRITES ARE ISOLATED, fully contained inside their equal width and height cell without touching the cell edges. No gridlines or dividers, no labels. Side on profile view, ALL facing LEFT, horizontal, elegant realistic anatomies. Hand drawn 16-bit pixel art in the style of a gorgeous cozy detailed indie fishing RPG. Clear dark navy outlines, bright little highlights, expressive glossy eyes, colorful shading of reflective scales, pixel clusters. NO extra graphics. Transparent background. All fish are roughly the SAME width from nose to tail with plenty of empty transparent margin all around. Row 1: sterlet sturgeon, Siberian sturgeon, Russian sturgeon, beluga sturgeon. Row 2: starry sturgeon, paddlefish, shovelnose sturgeon, Amur sturgeon. Row 3: Caspian roach, Caspian kutum, vimba bream, common nase. Row 4: barbel, marinka, yellowcheek carp, Amur catfish. No text, no padding between grid cells other than transparent empty space. No watermark, no characters.

## fish6.png

Game art spritesheet of 16 different fish species. Landscape wide 3:2 transparent canvas. EXACT uniform 4 columns by 4 rows grid, exactly 16 fish, distributed at even spacing. ALL INDIVIDUAL SPRITES ARE ISOLATED, fully contained inside their equal width and height cell without touching the cell edges. No gridlines or dividers, no labels. Side on profile view, ALL facing LEFT, horizontal, elegant realistic anatomies. Hand drawn 16-bit pixel art in the style of a gorgeous cozy detailed indie fishing RPG. Clear dark navy outlines, bright little highlights, expressive glossy eyes, colorful shading of reflective scales, pixel clusters. NO extra graphics. Transparent background. All fish are roughly the SAME width from nose to tail with plenty of empty transparent margin all around. Row 1: Volga zander, striped bass, bluegill, yellow perch. Row 2: European bullhead sculpin, Amur pike, snakehead, Amur sleeper catfish. Row 3: river lamprey, Baltic flounder, Baltic herring, alewife. Row 4: Caspian shad, freshwater clupeonella sprat, Amur bitterling, yellow catfish. No text, no padding between grid cells other than transparent empty space. No watermark, no characters.

## fish7.png

Game art spritesheet of 16 different fish species. Landscape wide 3:2 transparent canvas. EXACT uniform 4 columns by 4 rows grid, exactly 16 fish, distributed at even spacing. ALL INDIVIDUAL SPRITES ARE ISOLATED, fully contained inside their equal width and height cell without touching the cell edges. No gridlines or dividers, no labels. Side on profile view, ALL facing LEFT, horizontal, elegant realistic anatomies. Hand drawn 16-bit pixel art in the style of a gorgeous cozy detailed indie fishing RPG. Clear dark navy outlines, bright little highlights, expressive glossy eyes, colorful shading of reflective scales, pixel clusters. NO extra graphics. Transparent background. All fish are roughly the SAME width from nose to tail with plenty of empty transparent margin all around. Row 1: Atlantic cod, haddock, pollock, saithe. Row 2: whiting, ling, tusk cusk, navaga cod. Row 3: red ocean perch, wolffish, Atlantic halibut, spotted plaice. Row 4: turbot, common sole, dab flatfish, lemon sole flatfish. No text, no padding between grid cells other than transparent empty space. No watermark, no characters.

## fish8.png

Game art spritesheet of 16 different fish species. Landscape wide 3:2 transparent canvas. EXACT uniform 4 columns by 4 rows grid, exactly 16 fish, distributed at even spacing. ALL INDIVIDUAL SPRITES ARE ISOLATED, fully contained inside their equal width and height cell without touching the cell edges. No gridlines or dividers, no labels. Side on profile view, ALL facing LEFT, horizontal, elegant realistic anatomies. Hand drawn 16-bit pixel art in the style of a gorgeous cozy detailed indie fishing RPG. Clear dark navy outlines, bright little highlights, expressive glossy eyes, colorful shading of reflective scales, pixel clusters. NO extra graphics. Transparent background. All fish are roughly the SAME width from nose to tail with plenty of empty transparent margin all around. Row 1: Atlantic mackerel, Atlantic herring, European sprat, capelin. Row 2: garfish, horse mackerel, bluefish, Atlantic bonito tuna. Row 3: sea bass, gilt-head bream dorado, red mullet, grey mullet. Row 4: lumpfish, red gurnard, ballan wrasse, John Dory. No text, no padding between grid cells other than transparent empty space. No watermark, no characters.

## fish9.png

Game art spritesheet of 16 different fish species. Landscape wide 3:2 transparent canvas. EXACT uniform 4 columns by 4 rows grid, exactly 16 fish, distributed at even spacing. ALL INDIVIDUAL SPRITES ARE ISOLATED, fully contained inside their equal width and height cell without touching the cell edges. No gridlines or dividers, no labels. Side on profile view, ALL facing LEFT, horizontal, elegant realistic anatomies. Hand drawn 16-bit pixel art in the style of a gorgeous cozy detailed indie fishing RPG. Clear dark navy outlines, bright little highlights, expressive glossy eyes, colorful shading of reflective scales, pixel clusters. NO extra graphics. Transparent background. All fish are roughly the SAME width from nose to tail with plenty of empty transparent margin all around. Row 1: spiny dogfish shark, thornback skate, monkfish, conger eel. Row 2: European hake, blue whiting, Norway pout, rockling. Row 3: sea scorpion sculpin, greater weever, black goby, sandeel. Row 4: Atlantic bluefin tuna, porbeagle shark, Greenland halibut, redfish golden perch. No text, no padding between grid cells other than transparent empty space. No watermark, no characters.


### Новые виды водоёмов

Десять самостоятельных пейзажей `water-hd-0.jpg` … `water-hd-9.jpg` и основа зимней поверхности `water-winter.jpg` сгенерированы для этой игры. Пейзажи сохраняются в собственном разрешении 1672×941, загружаются отдельно от миниатюр, кадрируются по сектору и тонируются по сезону. Лунка, снасти, подписи, карты, рельеф, береговые контуры и маркеры являются игровым рендером. Схемы условны и не предназначены для реальной навигации.

### Textured low-poly fish in the game
The live fish renderer uses all 160 indexed models in `fish-model-00.dat`
through `fish-model-09.dat`. The usual species thumbnails stay available.
The model textures wrap the species art directly, including the eyes, gills
and fin markings; the pike and zander use the supplied pike/zander sheet.
Mouth attachment, swimming motion, water clipping, landing net and gaff run in
the original game renderer. Each record is loaded by the normal catalog ID.
To regenerate the resources from the separate 160-GLB catalog, unpack the
GLBs together with `manifest.json`, install Python dependencies NumPy and
Pillow, and run `python tools/pack_fish.py --source path/to/glb-and-manifest`.

### Sector-specific environments
Each of the 50 sectors has a distinct shoreline view made with GPT Image,
with separate frozen views for the 45 freshwater sectors. Spring and autumn
use the seasonal grade on the matching sector composition. These raster
backgrounds change the view, not the surveyed depths or casting limits.
The 10 `sector-art-WW.dat` resources contain independent JPEGs with a small
seek table; only viewed scenes are decoded, with a bounded eight-image cache.
