internal static partial class SpeciesProfiles3D {
    // Catalog 00–31. These are local changes to the underlying anatomical
    // form, not absolute dimensions: e.g. a thick pike is still a slim fish.
    // Body depth, tail spread and eye scale of 03–06 follow plate 08.
    //                      height girth  head  shoulder stock  snout  gape  dorsal tail   fork   eye
    internal static readonly SpeciesShape3[] S0 = {
        new SpeciesShape3(  1.10f, 1.02f, .96f,  .013f, 1.13f,  .91f, .87f, 1.06f, 1.03f,  .94f, 1.17f), // 00 Плотва
        new SpeciesShape3(  1.18f, 1.31f, .96f,  .053f, 1.21f,  .92f, .89f, 1.14f,  .86f,  .62f, 1.10f), // 01 Карась
        new SpeciesShape3(  1.06f,  .77f, .94f,  .020f,  .94f,  .98f,1.08f,  .91f,  .96f, 1.12f, 1.23f), // 02 Уклейка
        new SpeciesShape3(   .98f, 1.08f, .91f,  .058f,  .91f,  .86f, .80f,  .87f,  .96f,  .79f, 1.26f), // 03 Лещ
        new SpeciesShape3(   .94f, 1.16f,1.14f, -.024f, 1.05f, 1.26f,1.26f, 1.06f,  .96f,  .73f, 1.10f), // 04 Окунь
        new SpeciesShape3(   .96f, 1.17f,1.03f,  .048f, 1.31f,  .87f,1.07f,  .81f,  .83f,  .77f,  .92f), // 05 Щука
        new SpeciesShape3(  1.01f, 1.11f,1.06f, -.014f, 1.28f, 1.04f,1.24f,  .94f,  .86f,  .67f,  .95f), // 06 Судак
        new SpeciesShape3(  1.12f, 1.12f,1.03f,  .019f, 1.23f, 1.02f,1.11f, 1.02f, 1.12f,  .84f,  .89f), // 07 Карп

        new SpeciesShape3(  1.12f, 1.17f, .99f,  .036f, 1.25f, 1.09f,1.08f,  .93f,  .97f,  .60f,  .98f), // 08 Радужная форель
        new SpeciesShape3(   .89f, 1.05f,1.12f, -.064f, 1.14f, 1.09f,1.26f,  .81f,  .95f,  .97f,  .81f), // 09 Сом
        new SpeciesShape3(  1.10f,  .96f, .95f,  .027f, 1.29f,  .85f, .90f, 1.14f,  .99f,  .55f,  .84f), // 10 Линь
        new SpeciesShape3(   .93f, 1.30f,1.18f, -.032f, 1.24f, 1.19f,1.27f,  .98f,  .96f,  .80f,  .95f), // 11 Голавль
        new SpeciesShape3(   .94f, 1.04f,1.09f, -.053f,  .91f, 1.12f,1.17f,  .94f,  .98f,  .82f,  .83f), // 12 Налим
        new SpeciesShape3(   .94f, 1.05f, .86f,  .030f, 1.12f,  .79f, .86f, 1.16f, 1.03f, 1.02f, 1.05f), // 13 Хариус
        new SpeciesShape3(  1.05f, 1.14f,1.13f, -.019f, 1.17f, 1.24f,1.23f,  .99f,  .94f,  .55f,  .92f), // 14 Кумжа
        new SpeciesShape3(   .87f, 1.14f,1.08f,  .018f, 1.03f, 1.22f,1.30f, 1.03f, 1.15f, 1.16f,  .91f), // 15 Жерех

        new SpeciesShape3(  1.09f, 1.01f,1.03f,  .013f,  .98f,  .89f, .87f, 1.15f,  .96f,  .91f, 1.29f), // 16 Густера
        new SpeciesShape3(   .89f,  .97f,1.06f, -.015f, 1.08f, 1.04f, .94f, 1.01f,  .95f, 1.03f, 1.32f), // 17 Белоглазка
        new SpeciesShape3(   .85f,  .91f, .97f,  .023f,  .91f, 1.02f,1.04f, 1.07f, 1.04f, 1.12f, 1.06f), // 18 Синец
        new SpeciesShape3(   .93f,  .74f, .94f,  .064f,  .85f, 1.11f,1.23f,  .77f,  .91f, 1.19f, 1.14f), // 19 Чехонь
        new SpeciesShape3(  1.24f,  .98f, .92f,  .046f, 1.07f,  .91f, .94f, 1.11f, 1.10f, 1.01f, 1.12f), // 20 Краснопёрка
        new SpeciesShape3(  1.07f, 1.23f, .96f, -.008f, 1.15f,  .92f, .96f, 1.07f, 1.05f,  .98f,  .98f), // 21 Язь
        new SpeciesShape3(  1.15f,  .97f,1.05f, -.020f, 1.18f,  .88f, .92f,  .99f,  .98f, 1.08f, 1.09f), // 22 Елец
        new SpeciesShape3(  1.31f,  .86f, .85f,  .012f,  .90f,  .78f, .75f, 1.19f,  .89f,  .86f, 1.28f), // 23 Горчак

        new SpeciesShape3(   .91f,  .76f, .94f, -.024f, 1.04f,  .92f, .77f,  .82f, 1.24f, 1.04f, 1.15f), // 24 Пескарь
        new SpeciesShape3(  1.29f,  .95f,1.15f, -.048f,  .82f,  .90f,1.03f, 1.31f, 1.29f,  .79f, 1.25f), // 25 Ёрш
        new SpeciesShape3(   .77f,  .73f, .91f, -.033f, 1.10f,  .80f, .83f,  .74f,  .99f,  .67f,  .89f), // 26 Усатый голец
        new SpeciesShape3(  1.32f, 1.21f,1.09f,  .054f, 1.32f,  .86f, .86f, 1.28f, 1.30f,  .62f,  .87f), // 27 Вьюн
        new SpeciesShape3(   .94f, 1.07f,1.01f,  .015f,  .91f, 1.06f,1.09f,  .94f,  .85f,  .97f,  .97f), // 28 Речной угорь
        new SpeciesShape3(   .72f,  .72f, .83f,  .042f, 1.02f,  .76f, .78f,  .72f,  .90f,  .73f,  .92f), // 29 Щиповка
        new SpeciesShape3(  1.22f,  .86f, .93f,  .022f,  .99f,  .87f, .87f, 1.03f,  .92f, 1.09f, 1.19f), // 30 Быстрянка
        new SpeciesShape3(  1.16f, 1.19f,1.26f, -.065f, 1.19f, 1.12f,1.22f,  .91f, 1.15f,  .89f, 1.22f)  // 31 Бычок-кругляк
    };
}
