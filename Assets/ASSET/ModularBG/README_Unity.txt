QUIZNAP MODULAR 2D BACKGROUND PACK
==================================
Ekstrak folder ModularBG/ ini ke dalam: Assets/ASSET/ModularBG/

Daftar Layer & Pengaturan Unity:
1. BG_Sky_Hills_Clean.png         -> Background penuh, pasang AspectRatioFitter (EnvelopeParent)
2. Prop_Mosque_Side.png           -> Anchor Kiri/Kanan Bawah (flip Scale X = -1 untuk sisi kanan), preserveAspect = true
3. Prop_Branch_Lanterns_TopLeft.png -> Anchor Kiri/Kanan Atas (flip Scale X = -1 untuk kanan atas), preserveAspect = true
4. Prop_Bush_Flowers.png          -> Anchor Pojok Kiri/Kanan Bawah (flip Scale X = -1 untuk kanan), preserveAspect = true
5. Prop_WoodSign_Double.png       -> Anchor Tengah (0.5, 0.5), jadikan parent tombol menu, preserveAspect = true
6. Char_Kahfi_Welcome.png         -> Anchor Kanan Bawah, preserveAspect = true (bisa ditambah idle breathing LeanTween)

Semua prop memiliki background transparan (RGBA) siap langsung pakai sebagai Sprite (2D and UI) di Unity!
