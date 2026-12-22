# ZAMERT kılavuzu

Sürüm 4.1.0. Harita yapanlar ve sunucu sahipleri için.

**Buradan başla:** [Kurulum](install.md) · [Hızlı başlangıç: ilk modun](quickstart.md) · [Resimli anlatım](wiki.md)

**ZAMERT Nextgen:** [Modlar](mods.md) · [Tarifler](cookbook.md) · [Stüdyo](studio.md) · [Değerler](values.md) · [Tanımlar](definitions.md) · [Paketler](packages.md) · [Paneller ve SCP:SL 15.0](game15.md) · [Bütün bloklar](blocks.md) · [Komutlar ve config](commands.md) · [Geliştiriciler için](developers.md)

**Klasik bileşenler:** [Unity](unity.md) · [Lua](lua.md) · [Bileşenler](components.md) · [Kapılar ve prefab](doors.md) · [Sunucu config'i](server.md)

[Türkçe](index.md) · [English](../en/index.md) · [Русский](../ru/index.md) · [中文](../zh/index.md) · [한국어](../ko/index.md)

ZAMERT, SCP: SL haritalarına mantık ekler. Unity'de *şu olunca bunu yap* türünden bloklar dizersin; ister bir MER schematic'indeki objelere, ister bütün sunucuya. Özel eşya ve roller, komutlar, menüler, HUD yazıları, bölgeler, NPC'ler, lobiler ve oyun modları da böyle yapılır.

Haritayı mantığıyla birlikte [mod](mods.md) olarak paylaşabilirsin: sunucu sahibinin bir klasöre kopyaladığı tek bir dosya.

![Derleme yolu](../assets/pipeline.svg)

## Bloklar mı, klasik yöntem mi?

**[Stüdyo](studio.md)** ile başla: *Oyuncu bunu kullanınca > kapıyı aç, ipucu göster*. Klasik bileşenlerin ve Lua'nın yaptıklarını da, çok daha fazlasını da yapar. Klasik bileşenler ve Lua tam eskisi gibi çalışmaya devam eder; eski haritalarda bir şey değiştirmen gerekmez.

Mantık yazmanın klasik yolları:

- **Lua Module**, boş bir objeye ya da bir meshe eklenir. Gerçek Lua'dır: `if`, `for`, `while`, `api.wait`.
- **Function Executor**, schematic kökünde durur. `{Name}-Functions.json` olarak kaydedilen bir düğüm listesidir (`If`, `While`, `Wait`, `SendMessage`, …). Eski haritalar bunu kullanır. Hâlâ çalışır.

Interactable Object, Health Object ve diğer eski bileşenler hâlâ eskisiyle aynı dosyalara derlenir.
