internal static partial class SpeciesProfiles3D {
    // Catalog 96..127. Multipliers modify the anatomical form, not the diet code.
    // Height, girth, head, shoulder offset, peduncle, snout, gape, dorsal, tail, fork, eye.
    internal static readonly SpeciesShape3[] S3 = {
        // A shorter-jawed zander relative, striped bass, disc-like bluegill, yellow perch.
        new SpeciesShape3(1.09f, 1.03f, .97f, -.012f, 1.05f, .88f, .81f, 1.06f, 1.02f, .82f, 1.13f), // 96 Берш
        new SpeciesShape3(1.02f, 1.17f, 1.17f, -.029f, .92f, 1.15f, 1.26f, 1.12f, 1.20f, 1.04f, .99f), // 97 Полосатый лаврак
        new SpeciesShape3(1.15f, .90f, .93f,  .031f, .87f, .76f, .73f, .87f, 1.05f, .60f, 1.16f), // 98 Синежаберник
        new SpeciesShape3(.91f, .97f, .98f, -.017f, 1.08f, .99f, .96f, 1.03f, 1.03f, .89f, 1.06f), // 99 Жёлтый окунь

        // Forward-heavy, wide-cheeked sculpin vs long, narrow ambush predators.
        new SpeciesShape3(.97f, 1.19f, 1.28f, -.065f, .79f, .83f, 1.23f, .91f, 1.26f, .56f, 1.16f), // 100 Подкаменщик
        new SpeciesShape3(.94f, 1.04f, 1.07f,  .048f, 1.13f, 1.09f, 1.04f, 1.12f, 1.13f, .96f, .96f), // 101 Амурская щука
        new SpeciesShape3(1.06f, 1.08f, 1.18f, -.027f, 1.32f, 1.23f, 1.30f, 1.24f, 1.28f, .57f, .86f), // 102 Змееголов
        new SpeciesShape3(.93f, 1.04f, 1.13f, -.058f, 1.02f, .91f, 1.23f, .74f, .92f, .60f, .76f), // 103 Сом Солдатова
        new SpeciesShape3(.87f, .89f, 1.05f,  .025f, 1.20f, .76f, 1.19f, .81f, .81f, .55f, .94f), // 104 Речная минога
        new SpeciesShape3(.93f, 1.02f, 1.01f,  .009f, 1.13f, .88f, .83f, 1.13f, 1.21f, .63f, 1.01f), // 105 Речная камбала

        // Herring relatives have a narrow keel, small tail stock and a distinct fork.
        new SpeciesShape3(1.31f, .84f, 1.05f, -.022f, .87f, .92f, .92f, 1.14f, 1.10f, 1.20f, 1.22f), // 106 Каспийский пузанок
        new SpeciesShape3(.96f, 1.06f, .95f,  .017f, .88f, .98f, 1.09f, 1.15f, 1.13f, 1.27f, 1.02f), // 107 Американская сельдь
        new SpeciesShape3(.91f, .95f, 1.08f, -.011f, .93f, 1.06f, 1.21f, 1.05f, 1.18f, 1.30f, 1.11f), // 108 Черноспинка
        new SpeciesShape3(1.07f, .76f, .92f,  .034f, .89f, .84f, .90f, .83f, .97f, 1.25f, 1.20f), // 109 Тюлька
        new SpeciesShape3(1.31f, .81f, .84f,  .013f, .91f, .74f, .73f, 1.20f, .96f, .97f, 1.23f), // 110 Амурский горчак
        new SpeciesShape3(.91f, .77f, .97f, -.023f, 1.21f, .83f, .79f, 1.32f, 1.21f, 1.24f, 1.28f), // 111 Скрипун

        // Gadoids: heavy cod, high first dorsal on haddock, slimmer open-water species.
        new SpeciesShape3(1.14f, 1.21f, 1.22f, -.037f, 1.03f, 1.09f, 1.28f, 1.02f, .92f, .61f, .98f), // 112 Атлантическая треска
        new SpeciesShape3(1.08f, .97f, .97f, -.019f, .90f, .89f, .85f, 1.29f, .99f, 1.16f, 1.15f), // 113 Пикша
        new SpeciesShape3(.91f, .89f, 1.06f, -.012f, .83f, 1.03f, 1.15f, .89f, .91f, 1.06f, 1.20f), // 114 Минтай
        new SpeciesShape3(.97f, 1.08f, 1.01f,  .012f, .94f, 1.10f, 1.11f, .94f, 1.10f, 1.26f, .91f), // 115 Сайда
        new SpeciesShape3(.85f, .90f, .99f,  .024f, .88f, 1.12f, 1.08f, .99f, .82f, .77f, 1.12f), // 116 Мерланг
        new SpeciesShape3(.73f, .79f, .94f, -.040f, 1.09f, 1.25f, 1.26f, .92f, .88f, .64f, .92f), // 117 Мольва
        new SpeciesShape3(1.15f, 1.16f, 1.08f, -.023f, 1.23f, .90f, 1.16f, 1.12f, 1.06f, .58f, 1.03f), // 118 Менёк
        new SpeciesShape3(.92f, 1.00f, .92f, -.031f, .96f, .95f, .89f, .96f, .81f, .83f, 1.18f), // 119 Навага
        new SpeciesShape3(1.12f, 1.15f, 1.24f, -.049f, .96f, .93f, 1.20f, 1.08f, .95f, .64f, 1.31f), // 120 Морской окунь
        new SpeciesShape3(1.20f, 1.29f, 1.31f, -.067f, 1.12f, .78f, 1.32f, 1.25f, .90f, .55f, .93f), // 121 Зубатка

        // Flatfish retain the one-sided eyes and thin section of the base form.
        // The oval sole already gets an additional 0.63 height factor in Section().
        new SpeciesShape3(.84f, 1.31f, 1.19f,  .047f, .90f, 1.22f, 1.29f, 1.08f, 1.29f, 1.18f, .85f), // 122 Белокорый палтус
        new SpeciesShape3(1.01f, 1.07f, .97f,  .019f, .98f, .92f, .85f, 1.16f, 1.20f, .74f, 1.01f), // 123 Морская камбала
        new SpeciesShape3(1.16f, 1.29f, 1.13f,  .042f, .82f, .90f, 1.25f, 1.29f, 1.20f, .68f, .95f), // 124 Тюрбо
        new SpeciesShape3(1.03f, .82f, .89f,  .052f, 1.25f, .76f, .73f, .99f, .86f, .57f, .83f), // 125 Морской язык
        new SpeciesShape3(.87f, .83f, .95f,  .028f, .92f, 1.07f, .95f, 1.10f, 1.06f, .69f, 1.17f), // 126 Ершоватка
        new SpeciesShape3(.98f, .95f, .85f,  .040f, .86f, .75f, .72f, 1.03f, 1.11f, .66f, 1.08f)  // 127 Малоротая камбала
    };
}
