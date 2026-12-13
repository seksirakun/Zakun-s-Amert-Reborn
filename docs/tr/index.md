# ZAMERT kılavuzu

Sürüm 3.0.0. Harita yapanlar ve sunucu sahipleri için.

**Buradan başla:** [Kurulum](install.md) · [Hızlı başlangıç: ilk modun](quickstart.md) · [Resimli anlatım](wiki.md)

**ZAMERT Nextgen** (bloklar, kod yok): [Modlar](mods.md) · [Tarifler](cookbook.md) · [Stüdyo](studio.md) · [Değerler](values.md) · [Tanımlar](definitions.md) · [Paketler](packages.md) · [Bütün bloklar](blocks.md) · [Komutlar ve config](commands.md) · [Geliştiriciler için](developers.md)

**Klasik bileşenler:** [Unity](unity.md) · [Lua](lua.md) · [Bileşenler](components.md) · [Kapılar ve prefab](doors.md) · [Sunucu config'i](server.md)

[Türkçe](index.md) · [English](../en/index.md) · [Русский](../ru/index.md) · [中文](../zh/index.md) · [한국어](../ko/index.md)

ZAMERT ile eklenti (plugin) yazmadan oyunu değiştirebilirsin. Unity'de *şu olunca bunu yap* diyen bloklar dizersin: ister bir ProjectMER schematic'indeki objelere, ister bütün sunucuya. Özel eşyalar ve roller, komutlar, menüler, HUD yazıları, bölgeler, yolunu kendi bulan karakterler, lobiler ve oyun modları hep böyle yapılır.

Bitirdiğin bir fikri [mod](mods.md) olarak paylaşırsın: sunucu sahibinin bir klasöre attığı tek bir dosya. Haritası kendiliğinden belirir ve mantığı çalışır.

![Derleme yolu](../assets/pipeline.svg)

## Bloklar mı, klasik yöntem mi?

**[Stüdyo](studio.md)** ile başla: *Oyuncu bunu kullanınca > kapıyı aç, ipucu göster*. Klasik bileşenlerin ve Lua'nın yaptıklarını da, çok daha fazlasını da yapar. Klasik bileşenler ve Lua tam eskisi gibi çalışmaya devam eder; eski haritalarda bir şey değiştirmen gerekmez.

Mantık yazmanın klasik yolları:

- **Lua Module**, boş bir objeye ya da bir meshe eklenir. Gerçek Lua'dır: `if`, `for`, `while`, `api.wait`.
- **Function Executor**, schematic kökünde durur. `{Name}-Functions.json` olarak kaydedilen bir düğüm listesidir (`If`, `While`, `Wait`, `SendMessage`, …). Eski haritalar bunu kullanır. Hâlâ çalışır.

Interactable Object, Health Object ve diğer eski bileşenler hâlâ eskisiyle aynı dosyalara derlenir.
