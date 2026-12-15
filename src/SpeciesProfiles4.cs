internal static partial class SpeciesProfiles3D {
    // Marine catalog 128..159. Multipliers are relative to each base form.
    // Height, girth, head, shoulder shift, peduncle, snout, gape, dorsal,
    // caudal span, fork depth, eye. The shift alone is in body lengths.
    internal static readonly SpeciesShape3[] S4 = {
        // Schooling fish: an almost round mackerel, keeled herring and sprat,
        // then the slimmer, relatively large-eyed capelin.
        new SpeciesShape3(1.11f, 1.03f, 1.07f,  .018f, .78f, 1.11f, 1.06f, .92f, .96f, 1.18f, 1.15f), // 128 Скумбрия
        new SpeciesShape3(1.23f, .88f, .97f, -.014f, .96f, .95f, 1.09f, 1.12f, 1.06f, 1.22f, 1.06f), // 129 Атлантическая сельдь
        new SpeciesShape3(1.16f, .79f, 1.09f, -.034f, 1.08f, .84f, .96f, .86f, .84f, 1.09f, 1.25f), // 130 Шпрот
        new SpeciesShape3(.84f, .88f, 1.03f,  .028f, .90f, 1.05f, 1.17f, .93f, .87f, .98f, 1.19f), // 131 Мойва

        // Garfish already inherits a very slim pike and a long jaw. Bonito
        // has a thick section, but tapers abruptly at the caudal keels.
        new SpeciesShape3(1.11f, .76f, 1.19f,  .066f, 1.08f, 1.31f, .75f, .78f, .84f, 1.12f, .92f), // 132 Сарган
        new SpeciesShape3(1.25f, .79f, 1.02f, -.027f, .80f, .91f, .93f, 1.05f, 1.08f, 1.29f, 1.31f), // 133 Ставрида
        new SpeciesShape3(1.20f, 1.01f, 1.24f, -.008f, 1.04f, 1.15f, 1.31f, .83f, 1.17f, 1.08f, .97f), // 134 Луфарь
        new SpeciesShape3(1.26f, .99f, .99f, -.036f, .72f, 1.10f, 1.06f, .98f, 1.04f, 1.24f, 1.01f), // 135 Пеламида
        new SpeciesShape3(1.28f, 1.04f, 1.15f,  .004f, 1.21f, 1.06f, 1.19f, 1.12f, 1.03f, .81f, 1.04f), // 136 Лаврак
        new SpeciesShape3(1.13f, 1.31f, 1.16f, -.031f, .85f, .91f, .86f, .92f, 1.07f, .93f, 1.23f), // 137 Дорада
        new SpeciesShape3(.93f, 1.05f, 1.15f, -.048f, 1.01f, 1.13f, .76f, 1.18f, 1.05f, 1.14f, 1.22f), // 138 Барабулька
        new SpeciesShape3(.84f, 1.28f, .94f,  .017f, 1.20f, .85f, .73f, .91f, .95f, .96f, .99f), // 139 Кефаль

        // The globular lumpsucker and the thin, high-sided John Dory should
        // differ most dramatically when the catch rolls toward the camera.
        new SpeciesShape3(1.32f, 1.32f, 1.27f, -.063f, .83f, .74f, .81f, .82f, .88f, .55f, 1.16f), // 140 Пинагор
        new SpeciesShape3(.91f, 1.23f, 1.29f, -.057f, .74f, 1.20f, .96f, 1.30f, .97f, .81f, 1.14f), // 141 Морской петух
        new SpeciesShape3(1.24f, 1.07f, 1.04f, -.018f, 1.29f, 1.12f, .91f, .99f, .93f, .56f, 1.07f), // 142 Губан
        new SpeciesShape3(1.08f, .74f, 1.30f,  .030f, .73f, 1.22f, 1.32f, 1.32f, .74f, .55f, 1.32f), // 143 Солнечник

        // These four have their own base forms, including the skate's wings,
        // the angler's broad head and the conger's continuous median fin.
        new SpeciesShape3(.83f, .82f, 1.08f,  .032f, .87f, 1.23f, .88f, .84f, .95f, 1.04f, 1.19f), // 144 Катран
        new SpeciesShape3(.85f, 1.13f, .93f, -.037f, .75f, 1.16f, .78f, .74f, 1.14f, .67f, 1.21f), // 145 Морская лисица
        new SpeciesShape3(.92f, 1.04f, 1.32f, -.070f, .76f, .77f, 1.32f, 1.17f, 1.16f, .62f, 1.24f), // 146 Морской чёрт
        new SpeciesShape3(1.23f, 1.26f, 1.21f, -.032f, 1.17f, 1.12f, 1.20f, 1.27f, .81f, .57f, 1.03f), // 147 Морской угорь

        // Open-water gadoids, a tapered rockling, then bottom fish with
        // stronger head-to-body contrast and shorter, fan-shaped tails.
        new SpeciesShape3(.86f, .81f, 1.21f, -.021f, .88f, 1.18f, 1.31f, 1.06f, .92f, .83f, 1.27f), // 148 Хек
        new SpeciesShape3(1.03f, .83f, 1.10f, -.010f, .79f, 1.09f, 1.13f, 1.03f, .92f, 1.06f, 1.30f), // 149 Путассу
        new SpeciesShape3(1.19f, .93f, 1.17f, -.029f, .95f, .97f, 1.01f, 1.22f, .91f, .87f, 1.28f), // 150 Тресочка Эсмарка
        new SpeciesShape3(.96f, .91f, 1.08f, -.040f, 1.03f, .92f, .98f, 1.15f, .97f, .60f, 1.06f), // 151 Морской налим
        new SpeciesShape3(1.32f, 1.30f, 1.31f, -.069f, .75f, 1.05f, 1.30f, 1.26f, 1.23f, .61f, 1.19f), // 152 Морской скорпион
        new SpeciesShape3(.77f, .92f, 1.01f,  .011f, 1.03f, .81f, 1.22f, 1.27f, .86f, .57f, 1.18f), // 153 Морской дракон
        new SpeciesShape3(1.10f, 1.05f, 1.16f, -.042f, 1.13f, .89f, 1.10f, .92f, 1.20f, .55f, 1.23f), // 154 Чёрный бычок
        new SpeciesShape3(.73f, .72f, .84f,  .051f, .85f, 1.27f, .89f, .73f, .73f, 1.13f, .83f), // 155 Песчанка

        // Large pelagics have substantial mass forward of a narrow tail.
        new SpeciesShape3(1.01f, 1.27f, 1.02f, -.041f, .72f, 1.09f, 1.10f, 1.18f, 1.22f, 1.35f, .91f), // 156 Синий тунец
        new SpeciesShape3(1.12f, 1.26f, 1.07f, -.025f, .83f, 1.15f, 1.24f, 1.06f, 1.29f, 1.15f, .90f), // 157 Сельдевая акула
        new SpeciesShape3(.78f, 1.17f, 1.14f,  .043f, 1.10f, 1.07f, 1.20f, 1.21f, 1.31f, .82f, 1.18f), // 158 Чёрный палтус
        new SpeciesShape3(1.10f, 1.18f, 1.24f, -.038f, .98f, .96f, 1.24f, 1.08f, .98f, .68f, 1.32f)  // 159 Золотистый окунь
    };
}
