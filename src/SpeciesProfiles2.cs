internal static partial class SpeciesProfiles3D {
    // Catalog 64..95. Profiles are relative to the mesh of each family.
    // Columns: height, girth, head, shoulder offset, peduncle, snout, gape,
    //          dorsal spread, caudal spread, fork depth, eye.
    internal static readonly SpeciesShape3[] S2 = {
        // Whitefish: contrast the sharp omul and the much deeper broad whitefish.
        new SpeciesShape3(.86f, .94f, .98f,  .014f, .94f, 1.05f, .94f, 1.04f, 1.04f, 1.16f, 1.12f), // 64 Байкальский омуль
        new SpeciesShape3(1.11f, 1.01f, .90f, -.024f, .91f, .86f, .88f, 1.13f, .99f, 1.05f, 1.08f), // 65 Пелядь
        new SpeciesShape3(1.20f, 1.23f, 1.06f, -.039f, 1.13f, 1.14f, .75f, 1.07f, 1.10f, .92f, .89f), // 66 Чир
        new SpeciesShape3(.99f, 1.10f, 1.03f, -.026f, 1.08f, 1.17f, .80f, 1.02f, 1.06f, 1.03f, .91f), // 67 Муксун
        new SpeciesShape3(.81f, 1.02f, 1.22f,  .030f, 1.14f, 1.21f, 1.30f, .96f, 1.16f, 1.17f, .86f), // 68 Нельма
        new SpeciesShape3(.87f, 1.09f, .96f,  .022f, 1.02f, .87f, .93f, .91f, .88f, .89f, 1.18f), // 69 Тугун
        new SpeciesShape3(.78f, 1.17f, .92f,  .008f, 1.19f, 1.12f, .74f, .96f, .98f, 1.06f, .98f), // 70 Валёк
        new SpeciesShape3(.82f, .98f, 1.04f,  .041f, .90f, 1.09f, 1.03f, .96f, 1.09f, 1.24f, 1.04f), // 71 Ледовитоморский омуль

        // Slender smelts, a tapering oilfish, then the front-heavy sculpins.
        new SpeciesShape3(.90f, .77f, 1.07f, -.018f, .96f, 1.08f, 1.14f, .87f, .86f, 1.08f, 1.24f), // 72 Европейская корюшка
        new SpeciesShape3(.84f, .85f, 1.18f,  .020f, 1.07f, 1.19f, 1.26f, .90f, .92f, 1.16f, 1.11f), // 73 Азиатская корюшка
        new SpeciesShape3(.89f, .84f, 1.28f, -.066f, .73f, 1.16f, 1.28f, 1.17f, .74f, .60f, 1.13f), // 74 Большая голомянка
        new SpeciesShape3(1.02f, 1.13f, 1.13f, -.045f, .86f, .89f, 1.09f, .96f, 1.17f, .64f, 1.14f), // 75 Байкальская широколобка
        new SpeciesShape3(.94f, 1.04f, 1.04f, -.026f, .98f, .94f, 1.01f, 1.10f, 1.10f, .69f, 1.21f), // 76 Желтокрылка
        new SpeciesShape3(1.10f, 1.22f, 1.30f, -.065f, .77f, .83f, 1.29f, .83f, 1.03f, .60f, 1.18f), // 77 Большеголовая широколобка
        new SpeciesShape3(1.30f, .94f, 1.08f, -.010f, .73f, 1.12f, .85f, .86f, .74f, .59f, 1.30f), // 78 Трёхиглая колюшка
        new SpeciesShape3(1.17f, 1.02f, .92f,  .010f, 1.08f, .85f, .78f, 1.05f, .88f, .82f, 1.19f), // 79 Озёрный гольян

        // The base already supplies an asymmetric tail and a flattened paddle.
        new SpeciesShape3(.88f, .83f, 1.04f, -.012f, .82f, 1.20f, .81f, .94f, .91f, .97f, 1.04f), // 80 Стерлядь
        new SpeciesShape3(1.07f, 1.06f, 1.06f, -.018f, 1.04f, 1.07f, 1.00f, 1.02f, 1.04f, 1.06f, .86f), // 81 Сибирский осётр
        new SpeciesShape3(1.15f, 1.17f, 1.09f, -.032f, 1.09f, .83f, 1.04f, 1.10f, .99f, .95f, .83f), // 82 Русский осётр
        new SpeciesShape3(1.27f, 1.27f, 1.26f, -.046f, 1.22f, .76f, 1.32f, 1.14f, 1.17f, .89f, .74f), // 83 Белуга
        new SpeciesShape3(.81f, .78f, 1.10f,  .046f, .85f, 1.32f, .87f, 1.07f, .95f, 1.11f, .91f), // 84 Севрюга
        new SpeciesShape3(.98f, 1.06f, 1.19f,  .067f, 1.02f, 1.31f, 1.30f, 1.24f, 1.26f, 1.16f, .75f), // 85 Веслонос
        new SpeciesShape3(.78f, 1.15f, 1.21f, -.053f, .73f, 1.17f, .85f, .86f, .85f, 1.20f, .78f), // 86 Лопатонос
        new SpeciesShape3(1.00f, .99f, 1.12f,  .021f, .95f, 1.15f, .98f, .95f, 1.10f, 1.09f, .84f), // 87 Амурский осётр

        // Laterally compressed roach, river runners, then two long predators.
        new SpeciesShape3(1.12f, .96f, .94f, -.017f, .97f, .86f, .83f, 1.15f, 1.04f, 1.06f, 1.19f), // 88 Вобла
        new SpeciesShape3(.95f, 1.15f, .97f,  .013f, 1.14f, 1.02f, .93f, .97f, 1.14f, 1.15f, .92f), // 89 Кутум
        new SpeciesShape3(1.04f, .92f, .98f, -.019f, .91f, 1.24f, .79f, 1.04f, .97f, 1.03f, 1.05f), // 90 Рыбец
        new SpeciesShape3(.88f, 1.01f, .91f,  .027f, 1.09f, 1.18f, .74f, 1.07f, 1.02f, 1.12f, .98f), // 91 Подуст
        new SpeciesShape3(.83f, 1.26f, 1.10f, -.011f, 1.22f, 1.21f, .93f, 1.18f, 1.13f, 1.20f, .81f), // 92 Усач
        new SpeciesShape3(.80f, 1.09f, 1.04f,  .031f, 1.16f, 1.09f, .86f, 1.08f, .99f, 1.09f, .93f), // 93 Маринка
        new SpeciesShape3(.74f, .98f, 1.19f,  .045f, .91f, 1.26f, 1.31f, .88f, 1.21f, 1.29f, .88f), // 94 Желтощёк
        new SpeciesShape3(.79f, .88f, 1.06f, -.055f, .82f, .86f, 1.15f, .72f, .91f, .58f, .84f)  // 95 Амурский сом
    };
}
