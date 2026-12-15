using System;

partial class Game {
    const int BaitBalance=1<<7,BaitPirk=1<<9,BaitIceSpoon=1<<11;

    static BaitSpec[] ExpandedBaitEntries(){
        // Winter hard baits stay in their own methods; vibration lures
        // additionally work with cast-and-retrieve spinning rods.
        return new[]{
            new BaitSpec("Уклеечный мерцальник","Вертушки",7,1.8,true,BaitSpin),
            new BaitSpec("Вишнёвое крыло","Вертушки",7,2.9,true,BaitSpin),
            new BaitSpec("Лимонная оса","Вертушки",7,3.2,true,BaitSpin),
            new BaitSpec("Крапчатый жук","Вертушки",7,4.4,true,BaitSpin),
            new BaitSpec("Речной цикадник","Вертушки",7,5.9,true,BaitSpin,BaitSpin),
            new BaitSpec("Сумеречная ласточка","Вертушки",7,7.5,true,BaitSpin,BaitSpin),
            new BaitSpec("Каменская турбинка","Вертушки",7,9.3,true,BaitSpin,BaitSpin),
            new BaitSpec("Мокрая медь","Вертушки",7,11.4,true,BaitSpin,BaitSpin),
            new BaitSpec("Кованое перо","Вертушки",7,14.8,true,BaitSpin,BaitSpin),
            new BaitSpec("Чайка с Волги","Вертушки",7,22.5,true,BaitSpin,BaitSpin),

            new BaitSpec("Перламутровая семечка","Колебалки",7,1.9,true,BaitSpin),
            new BaitSpec("Липовый лист","Колебалки",7,3.4,true,BaitSpin),
            new BaitSpec("Спелая рябина","Колебалки",7,5.2,true,BaitSpin),
            new BaitSpec("Тёмная волна","Колебалки",7,7.4,true,BaitSpin,BaitSpin),
            new BaitSpec("Литой пескарь","Колебалки",7,9.6,true,BaitSpin,BaitSpin),
            new BaitSpec("Малиновый шов","Колебалки",7,12.1,true,BaitSpin,BaitSpin),
            new BaitSpec("Каменная сельдь","Колебалки",7,14.9,true,BaitSpin,BaitSpin),
            new BaitSpec("Широкая бровка","Колебалки",7,18.3,true,BaitSpin,BaitSpin),
            new BaitSpec("Зелёный прибой","Колебалки",7,28.5,true,BaitSpin,BaitSpin),
            new BaitSpec("Створ маяка","Колебалки",7,40.6,true,BaitSpin,BaitSpin),

            new BaitSpec("Тихий голавлик","Воблеры",7,2.7,true,BaitSpin),
            new BaitSpec("Крошечный хрущ","Воблеры",7,4.1,true,BaitSpin),
            new BaitSpec("Латунная нимфа","Воблеры",7,5.6,true,BaitSpin),
            new BaitSpec("Щучий мальчишка","Воблеры",7,11.5,true,BaitSpin,BaitSpin),
            new BaitSpec("Ныряльщик с косы","Воблеры",6,15.8,true,BaitSpin,BaitSpin),
            new BaitSpec("Кобальтовый дозор","Воблеры",6,25.4,true,BaitSpin,BaitSpin),

            new BaitSpec("Вьюнок в иле","Силикон",6,2.1,true,BaitSpin|BaitJig),
            new BaitSpec("Хвост ряпушки","Силикон",6,3.3,true,BaitSpin|BaitJig),
            new BaitSpec("Перламутровый бокоплав","Силикон",6,4.8,true,BaitSpin|BaitJig),
            new BaitSpec("Длинная минога","Силикон",6,11.2,true,BaitSpin|BaitJig,BaitSpin),
            new BaitSpec("Морозная тюлька","Силикон",6,14.2,true,BaitSpin|BaitJig,BaitSpin),
            new BaitSpec("Хвост против течения","Силикон",6,24.6,true,BaitSpin|BaitJig,BaitSpin),

            new BaitSpec("Раттлин «Звон лунки»","Вибы",8,4.7,true,BaitBalance|BaitSpin),
            new BaitSpec("Раттлин «Окуневый звонок»","Вибы",8,5.8,true,BaitBalance|BaitSpin),
            new BaitSpec("Раттлин «Пепельный мотылёк»","Вибы",8,6.6,true,BaitBalance|BaitSpin),
            new BaitSpec("Раттлин «Серый ёрш»","Вибы",8,7.4,true,BaitBalance|BaitSpin),
            new BaitSpec("Раттлин «Мокрый уголь»","Вибы",8,8.5,true,BaitBalance|BaitSpin),
            new BaitSpec("Раттлин «Янтарный холод»","Вибы",8,9.7,true,BaitBalance|BaitSpin),
            new BaitSpec("Раттлин «Тёмная кромка»","Вибы",8,10.9,true,BaitBalance|BaitSpin),
            new BaitSpec("Раттлин «Снежная плотва»","Вибы",8,12.1,true,BaitBalance|BaitSpin),
            new BaitSpec("Раттлин «Щучий холодок»","Вибы",8,13.8,true,BaitBalance|BaitSpin),
            new BaitSpec("Раттлин «Волна подо льдом»","Вибы",8,15.2,true,BaitBalance|BaitSpin),
            new BaitSpec("Раттлин «Гул свала»","Вибы",8,16.7,true,BaitBalance|BaitSpin,BaitSpin),
            new BaitSpec("Раттлин «Зимний лосось»","Вибы",8,18.4,true,BaitBalance|BaitSpin,BaitSpin),
            new BaitSpec("Раттлин «Судачье эхо»","Вибы",8,20.5,true,BaitBalance|BaitSpin,BaitSpin),
            new BaitSpec("Раттлин «Северное окно»","Вибы",8,23.3,true,BaitBalance|BaitSpin,BaitSpin),
            new BaitSpec("Раттлин «Глухой торос»","Вибы",8,27.2,true,BaitBalance|BaitSpin,BaitSpin),
            new BaitSpec("Раттлин «Морской колокол»","Вибы",8,31.8,true,BaitBalance|BaitSpin,BaitSpin),

            new BaitSpec("Серебрянка подо льдом","Балансиры",8,3.8,true,BaitBalance),
            new BaitSpec("Чешуйчатый крохаль","Балансиры",8,5.1,true,BaitBalance),
            new BaitSpec("Морозный окунёк","Балансиры",8,6.3,true,BaitBalance),
            new BaitSpec("Угольный веер","Балансиры",8,7.7,true,BaitBalance),
            new BaitSpec("Белая тюлька","Балансиры",8,9.1,true,BaitBalance),
            new BaitSpec("Капризный ёрш","Балансиры",8,10.7,true,BaitBalance),
            new BaitSpec("Тёмный подводник","Балансиры",8,12.4,true,BaitBalance),
            new BaitSpec("Щучья рябушка","Балансиры",8,15.4,true,BaitBalance),
            new BaitSpec("Ледовая корюшка","Балансиры",8,19.2,true,BaitBalance),
            new BaitSpec("Зимний гольян","Балансиры",8,24.1,true,BaitBalance),

            new BaitSpec("Иней на крючке","Зимние блёсны",7,1.9,true,BaitIceSpoon),
            new BaitSpec("Ледовая крошка","Зимние блёсны",7,2.7,true,BaitIceSpoon),
            new BaitSpec("Северная игла","Зимние блёсны",7,3.6,true,BaitIceSpoon),
            new BaitSpec("Гвоздик заберега","Зимние блёсны",7,4.8,true,BaitIceSpoon),
            new BaitSpec("Медный наст","Зимние блёсны",7,6.1,true,BaitIceSpoon),
            new BaitSpec("Талая капля","Зимние блёсны",7,7.3,true,BaitIceSpoon),
            new BaitSpec("Серебряная лыжа","Зимние блёсны",7,8.9,true,BaitIceSpoon),
            new BaitSpec("Судачий отвес","Зимние блёсны",7,11.6,true,BaitIceSpoon),
            new BaitSpec("Глубокая лунка","Зимние блёсны",7,14.3,true,BaitIceSpoon),
            new BaitSpec("Ледорез плёса","Зимние блёсны",7,18.5,true,BaitIceSpoon),

            new BaitSpec("Вольфрамовая кроха","Мормышки",9,0.13,true,BaitMorm),
            new BaitSpec("Ледовая дробинка","Мормышки",9,0.19,true,BaitMorm),
            new BaitSpec("Чёрный муравей","Мормышки",9,0.24,true,BaitMorm),
            new BaitSpec("Капля чёрного льда","Мормышки",9,0.31,true,BaitMorm),
            new BaitSpec("Латунная личинка","Мормышки",9,0.38,true,BaitMorm),
            new BaitSpec("Банан из меди","Мормышки",9,0.46,true,BaitMorm),
            new BaitSpec("Кошачий зрачок","Мормышки",9,0.59,true,BaitMorm),
            new BaitSpec("Полосатая уралка","Мормышки",9,0.77,true,BaitMorm),
            new BaitSpec("Чёртик с глубины","Мормышки",9,1.12,true,BaitMorm),
            new BaitSpec("Тяжёлый муравей","Мормышки",9,1.58,true,BaitMorm),

            new BaitSpec("Сухая подёнка","Мушки",4,0.025,true,BaitFly),
            new BaitSpec("Ивовый ручейник","Мушки",4,0.038,true,BaitFly),
            new BaitSpec("Каменистая веснянка","Мушки",4,0.047,true,BaitFly),
            new BaitSpec("Лёгкое крылышко","Мушки",4,0.056,true,BaitFly),
            new BaitSpec("Пенная оса","Мушки",4,0.078,true,BaitFly),
            new BaitSpec("Мокрая рябинка","Мушки",4,0.093,true,BaitFly),
            new BaitSpec("Нимфа с бусиной","Мушки",4,0.14,true,BaitFly),
            new BaitSpec("Оливковый стример","Мушки",4,0.24,true,BaitFly),
            new BaitSpec("Пёстрый голавлик","Мушки",4,0.37,true,BaitFly),

            new BaitSpec("Соль и лазурь","Пилькеры",11,45,true,BaitPirk,BaitPirk),
            new BaitSpec("Латунный бычок","Пилькеры",11,60,true,BaitPirk,BaitPirk),
            new BaitSpec("Блестящая навага","Пилькеры",11,75,true,BaitPirk,BaitPirk),
            new BaitSpec("Сельдяной створ","Пилькеры",11,95,true,BaitPirk,BaitPirk),
            new BaitSpec("Туманная отмель","Пилькеры",11,110,true,BaitPirk,BaitPirk),
            new BaitSpec("Синяя штольня","Пилькеры",11,145,true,BaitPirk,BaitPirk),
            new BaitSpec("Белая коса фьорда","Пилькеры",11,175,true,BaitPirk,BaitPirk),
            new BaitSpec("Тресковый лом","Пилькеры",11,220,true,BaitPirk,BaitPirk),
            new BaitSpec("Тяжёлый фарватер","Пилькеры",11,285,true,BaitPirk,BaitPirk),

            new BaitSpec("Бульк на мели","Попперы",7,2.2,true,BaitSpin),
            new BaitSpec("Медвяная пенка","Попперы",7,3.4,true,BaitSpin),
            new BaitSpec("Красноголовик","Попперы",7,4.6,true,BaitSpin),
            new BaitSpec("Лягушачий всплеск","Попперы",7,5.7,true,BaitSpin),
            new BaitSpec("Заросшая бровка","Попперы",7,7.4,true,BaitSpin),
            new BaitSpec("Болотный плёск","Попперы",7,8.9,true,BaitSpin),
            new BaitSpec("Шипучая уклейка","Попперы",7,10.6,true,BaitSpin),
            new BaitSpec("Щучий хлопок","Попперы",7,13.4,true,BaitSpin),
            new BaitSpec("Утренний пловец","Попперы",7,16.9,true,BaitSpin,BaitSpin),
            new BaitSpec("Пена прибоя","Попперы",7,22.5,true,BaitSpin,BaitSpin),

            new BaitSpec("Веер кувшинок","Спиннербейты",7,4.9,true,BaitSpin),
            new BaitSpec("Чертёж щуки","Спиннербейты",7,6.2,true,BaitSpin),
            new BaitSpec("Медная скоба","Спиннербейты",7,7.8,true,BaitSpin),
            new BaitSpec("Осока на ветру","Спиннербейты",7,9.5,true,BaitSpin),
            new BaitSpec("Жёлтая бахрома","Спиннербейты",7,11.8,true,BaitSpin),
            new BaitSpec("Белая сдвоенка","Спиннербейты",7,13.3,true,BaitSpin),
            new BaitSpec("Камышовый кронштейн","Спиннербейты",7,15.9,true,BaitSpin),
            new BaitSpec("Ржавая рамка","Спиннербейты",7,18.7,true,BaitSpin),
            new BaitSpec("Вертлявый омут","Спиннербейты",7,23.1,true,BaitSpin),
            new BaitSpec("Тяжёлый ветряк","Спиннербейты",7,29.4,true,BaitSpin),

            new BaitSpec("Болотный тонковик","Черви",0,0.17,false,BaitBank|BaitMorm),
            new BaitSpec("Красный земляной червь","Черви",0,0.33,false,BaitBank),
            new BaitSpec("Глинистый червь","Черви",0,0.57,false,BaitBank),
            new BaitSpec("Розовый выползок","Черви",0,1.74,false,BaitBank),

            new BaitSpec("Личинка репейной моли","Личинки",2,0.064,false,BaitBank|BaitMorm),
            new BaitSpec("Проволочник","Личинки",2,0.22,false,BaitBank|BaitMorm),
            new BaitSpec("Мини-мотыль","Личинки",9,0.017,false,BaitBank|BaitMorm),
            new BaitSpec("Личинка слепня","Личинки",2,0.32,false,BaitBank|BaitMorm),
            new BaitSpec("Личинка комара-долгоножки","Личинки",2,0.43,false,BaitBank|BaitMorm),

            new BaitSpec("Полевой сверчок","Насекомые",4,0.39,false,BaitFloat|BaitFly),
            new BaitSpec("Летний слепень","Насекомые",4,0.12,false,BaitFloat|BaitFly),
            new BaitSpec("Водяной клоп","Насекомые",4,0.31,false,BaitFloat|BaitFly),
            new BaitSpec("Речная мошка","Насекомые",4,0.013,false,BaitFloat|BaitFly),
            new BaitSpec("Пёстрая веснянка","Насекомые",4,0.071,false,BaitFloat|BaitFly),

            new BaitSpec("Овсяные хлопья","Растительные",3,0.105,false,BaitBank),
            new BaitSpec("Запаренная пшеница","Растительные",1,0.14,false,BaitBank),
            new BaitSpec("Анисовое тесто","Растительные",3,0.42,false,BaitBank),
            new BaitSpec("Тесто с укропом","Растительные",3,0.46,false,BaitBank),
            new BaitSpec("Медовая кукуруза","Растительные",1,0.36,false,BaitBank),
            new BaitSpec("Гороховая мастырка","Растительные",3,0.73,false,BaitBank),
            new BaitSpec("Макароны-звёздочки","Растительные",3,0.25,false,BaitBank),

            new BaitSpec("Верховка-живец","Живцы",5,3.3,false,BaitLiveRig|BaitTipUp),
            new BaitSpec("Живец-пескарик","Живцы",5,10.8,false,BaitLiveRig|BaitTipUp|BaitMarineBottom),
            new BaitSpec("Малёк карася","Живцы",5,18.8,false,BaitLiveRig|BaitTipUp|BaitMarineBottom),
            new BaitSpec("Живой бычок","Живцы",5,22.1,false,BaitLiveRig|BaitTipUp|BaitMarineBottom,BaitMarineBottom),

            new BaitSpec("Морской пескожил","Морские наживки",10,1.3,false,0,BaitFloat|BaitMarineBottom),
            new BaitSpec("Мясо мидии","Морские наживки",10,1.8,false,0,BaitFloat|BaitMarineBottom),
            new BaitSpec("Кусочек скумбрии","Морские наживки",10,8.9,false,0,BaitMarineBottom),
            new BaitSpec("Хвост креветки","Морские наживки",10,3.2,false,0,BaitFloat|BaitMarineBottom),

            // Append-only: the first 223 IDs and all 62 unlimited natural baits
            // keep their old save semantics. Grams = one hook portion; the last
            // two columns are portions per pack and the price of the whole pack.
            new BaitSpec("Тигровый червь","Черви",0,.28,false,BaitBank|BaitMorm,0,20,6),
            new BaitSpec("Белый земляной червь","Черви",0,.52,false,BaitBank,0,15,5),
            new BaitSpec("Калифорнийский червь","Черви",0,.35,false,BaitBank|BaitMorm,0,18,7),
            new BaitSpec("Зелёный червь","Черви",0,.83,false,BaitBank,0,12,8),
            new BaitSpec("Канадский выползок","Черви",0,3.10,false,BaitBank,0,6,11),
            new BaitSpec("Пучок подлистников","Черви",0,1.42,false,BaitBank,0,8,9),

            new BaitSpec("Опарыш пинка","Личинки",2,.052,false,BaitBank|BaitMorm,0,30,4),
            new BaitSpec("Крупный опарыш","Личинки",2,.15,false,BaitBank|BaitMorm,0,24,6),
            new BaitSpec("Кастер","Личинки",2,.11,false,BaitBank,0,20,5),
            new BaitSpec("Мотыль лиманный","Личинки",9,.021,false,BaitBank|BaitMorm,0,35,6),
            new BaitSpec("Мотыль речной","Личинки",9,.037,false,BaitBank|BaitMorm,0,25,7),
            new BaitSpec("Мучной червь","Личинки",2,.20,false,BaitBank|BaitMorm,0,15,8),

            new BaitSpec("Усатый жук","Насекомые",4,.69,false,BaitFloat|BaitFly,0,8,7),
            new BaitSpec("Зелёный кузнечик","Насекомые",4,.45,false,BaitFloat|BaitFly,0,10,5),
            new BaitSpec("Голубая стрекоза","Насекомые",4,.21,false,BaitFloat|BaitFly,0,8,7),
            new BaitSpec("Белая подёнка","Насекомые",4,.042,false,BaitFloat|BaitFly,0,20,6),
            new BaitSpec("Июньский жук","Насекомые",4,.57,false,BaitFloat|BaitFly,0,8,8),
            new BaitSpec("Серый кузнечик","Насекомые",4,.62,false,BaitFloat|BaitFly,0,10,6),

            new BaitSpec("Сладкая кукуруза","Растительные",1,.41,false,BaitBank,0,25,4),
            new BaitSpec("Горох с чесноком","Растительные",1,.54,false,BaitBank,0,20,5),
            new BaitSpec("Ванильное тесто","Растительные",3,.49,false,BaitBank,0,20,4),
            new BaitSpec("Перловка с мёдом","Растительные",1,.13,false,BaitBank,0,30,5),
            new BaitSpec("Ржаной хлеб","Растительные",3,.34,false,BaitBank,0,20,3),
            new BaitSpec("Зёрна конопли","Растительные",1,.062,false,BaitBank,0,30,6),

            new BaitSpec("Живец-уклейка","Живцы",5,6.1,false,BaitLiveRig|BaitTipUp|BaitMarineBottom,0,6,9),
            new BaitSpec("Малёк окуня","Живцы",5,12.5,false,BaitLiveRig|BaitTipUp|BaitMarineBottom,0,5,11),
            new BaitSpec("Ёрш-живец","Живцы",5,20.7,false,BaitLiveRig|BaitTipUp|BaitMarineBottom,0,4,12),

            new BaitSpec("Северная креветка","Морские наживки",10,4.2,false,0,BaitFloat|BaitMarineBottom,10,8),
            new BaitSpec("Щупальце кальмара","Морские наживки",10,5.1,false,0,BaitMarineBottom,8,10),
            new BaitSpec("Полоска сайры","Морские наживки",10,7.6,false,0,BaitMarineBottom,8,9)
        };
    }

    static BaitSpec[] BuildFullBaitCatalog(BaitSpec[] legacy){
        if(legacy.Length!=BaitSavedSymbolCount)throw new InvalidOperationException("The legacy bait IDs cannot be renumbered.");
        BaitSpec[] extra=ExpandedBaitEntries();
        BaitSpec[] full=new BaitSpec[legacy.Length+extra.Length];
        Array.Copy(legacy,full,legacy.Length);
        Array.Copy(extra,0,full,legacy.Length,extra.Length);
        return full;
    }
}
