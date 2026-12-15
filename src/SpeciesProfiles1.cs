internal static partial class SpeciesProfiles3D {
    // Relative to the anatomical form, not to a single generic fish.
    // The first eight include both the high-backed deep form and two
    // long-bodied amurs, whose baseline section is already shallower.
    internal static readonly SpeciesShape3[] S1 = {
        //                depth  width   head  shoulder  stock  snout   gape   back   tail   fork    eye
        new SpeciesShape3(1.14f, 1.16f, 0.91f,  0.016f, 1.17f, 0.86f, 0.79f, 0.97f, 1.02f, 0.76f, 1.23f), // 32 Серебряный карась
        new SpeciesShape3(1.02f, 1.08f, 1.03f, -0.035f, 1.11f, 1.08f, 0.98f, 0.98f, 1.14f, 0.90f, 0.94f), // 33 Амурский сазан
        new SpeciesShape3(0.94f, 0.87f, 0.94f,  0.041f, 1.07f, 0.93f, 0.90f, 1.07f, 1.09f, 1.13f, 0.91f), // 34 Белый амур
        new SpeciesShape3(1.03f, 0.88f, 1.13f,  0.009f, 0.94f, 0.90f, 1.15f, 0.96f, 1.21f, 1.18f, 0.88f), // 35 Белый толстолобик
        new SpeciesShape3(1.10f, 1.02f, 1.27f, -0.024f, 0.99f, 1.04f, 1.29f, 1.05f, 1.24f, 1.15f, 0.97f), // 36 Пёстрый толстолобик
        new SpeciesShape3(0.88f, 0.91f, 1.02f,  0.057f, 1.17f, 1.11f, 0.96f, 0.88f, 1.05f, 1.04f, 0.82f), // 37 Чёрный амур
        new SpeciesShape3(1.12f, 1.13f, 0.94f, -0.041f, 1.13f, 1.09f, 0.76f, 0.91f, 1.07f, 0.88f, 0.84f), // 38 Чёрный буффало
        new SpeciesShape3(1.22f, 1.04f, 1.11f, -0.013f, 1.04f, 0.95f, 1.26f, 1.11f, 1.12f, 0.96f, 0.99f), // 39 Большеротый буффало

        // A wide, blunt sleeper contrasts with the narrow stickleback.
        // The sunfish and crappie are tall but laterally compressed;
        // the two bass carry the extra volume in the jaw and shoulders.
        new SpeciesShape3(1.08f, 0.77f, 0.86f,  0.034f, 0.91f, 0.75f, 0.91f, 0.85f, 0.90f, 1.05f, 1.28f), // 40 Верховка
        new SpeciesShape3(1.26f, 1.12f, 1.25f, -0.056f, 1.09f, 1.21f, 1.30f, 0.92f, 1.28f, 0.72f, 1.13f), // 41 Ротан
        new SpeciesShape3(1.03f, 0.81f, 1.08f, -0.017f, 0.73f, 1.13f, 0.78f, 0.79f, 0.80f, 0.71f, 1.24f), // 42 Девятииглая колюшка
        new SpeciesShape3(1.13f, 0.93f, 0.98f,  0.024f, 1.09f, 0.73f, 0.74f, 0.81f, 1.03f, 0.59f, 1.21f), // 43 Солнечный окунь
        new SpeciesShape3(0.99f, 1.21f, 1.27f, -0.042f, 1.18f, 1.27f, 1.32f, 0.73f, 1.12f, 0.56f, 1.02f), // 44 Большеротый окунь
        new SpeciesShape3(1.06f, 1.14f, 1.12f, -0.011f, 1.13f, 1.01f, 1.09f, 0.89f, 1.17f, 0.67f, 1.07f), // 45 Малоротый окунь
        new SpeciesShape3(1.29f, 0.87f, 1.08f,  0.044f, 0.91f, 1.04f, 1.18f, 1.07f, 1.23f, 0.73f, 1.25f), // 46 Чёрный краппи
        new SpeciesShape3(1.30f, 1.03f, 1.12f, -0.051f, 1.28f, 0.87f, 0.95f, 1.24f, 1.30f, 0.62f, 1.18f), // 47 Карликовый сомик

        // Salmonids: vary both the position of the shoulder and the
        // thickness of the tail stock, independently of caudal spread.
        new SpeciesShape3(1.02f, 1.01f, 0.96f,  0.018f, 0.88f, 1.05f, 0.97f, 0.98f, 1.04f, 0.86f, 0.95f), // 48 Сёмга
        new SpeciesShape3(1.26f, 0.98f, 1.05f, -0.044f, 0.82f, 1.17f, 1.12f, 1.11f, 1.09f, 0.89f, 0.98f), // 49 Горбуша
        new SpeciesShape3(1.12f, 1.04f, 1.13f, -0.015f, 1.09f, 1.24f, 1.27f, 0.97f, 1.15f, 0.78f, 1.01f), // 50 Кета
        new SpeciesShape3(1.18f, 0.93f, 0.96f,  0.039f, 0.94f, 1.01f, 0.96f, 1.04f, 1.10f, 0.96f, 1.13f), // 51 Нерка
        new SpeciesShape3(1.14f, 1.08f, 1.06f,  0.004f, 1.05f, 1.12f, 1.19f, 1.06f, 1.13f, 0.70f, 1.06f), // 52 Кижуч
        new SpeciesShape3(1.19f, 1.23f, 1.17f, -0.029f, 1.24f, 1.14f, 1.23f, 0.93f, 1.21f, 0.83f, 0.84f), // 53 Чавыча
        new SpeciesShape3(0.84f, 1.09f, 1.18f,  0.055f, 1.21f, 1.26f, 1.31f, 0.84f, 1.06f, 0.76f, 0.76f), // 54 Таймень
        new SpeciesShape3(1.06f, 0.98f, 0.92f, -0.020f, 1.08f, 1.10f, 0.84f, 1.08f, 0.99f, 0.87f, 1.11f), // 55 Ленок
        new SpeciesShape3(1.00f, 0.93f, 0.92f,  0.028f, 0.99f, 0.94f, 1.04f, 1.12f, 1.01f, 1.00f, 1.09f), // 56 Арктический голец
        new SpeciesShape3(1.11f, 1.14f, 1.09f, -0.026f, 1.27f, 0.92f, 1.14f, 1.21f, 1.03f, 0.57f, 1.03f), // 57 Ручьевая палия
        new SpeciesShape3(0.95f, 0.96f, 0.99f,  0.008f, 1.10f, 1.06f, 1.02f, 0.94f, 1.05f, 0.81f, 1.17f), // 58 Мальма
        new SpeciesShape3(1.07f, 1.12f, 1.15f,  0.042f, 0.94f, 1.15f, 1.20f, 0.96f, 1.18f, 1.22f, 0.98f), // 59 Озёрный голец

        // Sail-backed graylings versus the short-jawed, fork-tailed whitefish.
        new SpeciesShape3(1.05f, 1.06f, 0.96f, -0.026f, 1.08f, 0.88f, 0.90f, 1.04f, 1.01f, 0.93f, 1.11f), // 60 Байкальский хариус
        new SpeciesShape3(0.95f, 0.94f, 0.89f,  0.026f, 0.89f, 0.96f, 0.85f, 1.24f, 1.13f, 1.12f, 1.17f), // 61 Арктический хариус
        new SpeciesShape3(0.96f, 1.04f, 0.86f,  0.017f, 0.96f, 0.89f, 0.77f, 1.05f, 1.08f, 1.11f, 1.06f), // 62 Сиг
        new SpeciesShape3(0.77f, 0.79f, 0.92f,  0.048f, 0.87f, 0.79f, 0.87f, 0.89f, 1.01f, 1.17f, 1.31f), // 63 Ряпушка
    };
}
