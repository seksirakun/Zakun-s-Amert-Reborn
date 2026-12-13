# Değerler ve formüller

[Kılavuz](index.md) · [Stüdyo](studio.md) · [Değerler](values.md) · [Tanımlar](definitions.md) · [Paketler](packages.md) · [Bütün bloklar](blocks.md) · [Geliştiriciler](developers.md)

Alanların çoğunda bir şey yazman gerekmez: bir sayı kutusu, bir liste, bir renk, sahneden bir obje. Değerin sunucu çalışırken hesaplanması gerekiyorsa alanın sonundaki küçük düğmeye basıp **Formül** seç. **▾** düğmesi o yere yazılabilecek her şeyi listeler; adları ezberlemek zorunda değilsin.

Büyük-küçük harf fark etmez. Yazılar tırnak içinde yazılır: `"hello"`.

## Değerler nereden gelir

| Yazılan | Anlamı |
|---|---|
| `player` | Olayın ilgili olduğu oyuncu ya da *Her oyuncu için* bloğunun o an işlediği oyuncu. |
| `attacker`, `damage`, `item`, `door`, … | Olayın sana verdikleri. Olay kartında *Sana verdikleri* yazısının yanında listelenir. |
| `this` | Scriptin durduğu obje. Paketlerde yoktur, çünkü paketlerin objesi yoktur. |
| `score` | Bu scriptin, projenin ya da sunucunun bir değişkeni. |
| `money[player]` | Oyuncu başına tutulan bir değişken. Tek başına `money`, `player` oyuncusunun değeridir. |
| `everyone`, `alive`, `scps`, `roundTime` | Hazır değerler. |
| `ClassD`, `Medkit`, `Lcz914` | Bir oyun listesindeki değerler. Bulunduğu yer hangi listenin kastedildiğini belli etmiyorsa `RoleTypeId.ClassD` diye yaz. |
| `Round.IsStarted`, `Server.PlayerCount` | LabAPI'de tek bir tane olan şeyler. |

Nokta, bir şeyin sahip olduklarına götürür: `player.Nickname`, `player.Room.Name`, `player.CurrentItem.Type`. LabAPI'de herkese açık (public) olan her şey böyle okunabilir; *Değer ata* bloğu da değiştirilebilen her şeyi değiştirir, örneğin `player.Health` ya da `door.IsLocked`.

Bazı değerler yalnızca belirli türde şeylerde vardır. `player.CurrentItem.Levels` bir kart için çalışır, başka hiçbir eşyada bir şey vermez.

Bir şey eksik olduğunda hiçbir şey bozulmaz. Kimse saldırmadıysa `attacker.Nickname` boştur; oyuncu isteyen bir blok, oyuncu yoksa bir şey yapmaz.

## Karşılaştırma

| Yazılan | Anlamı |
|---|---|
| `player.Role == ClassD` | eşittir |
| `player.Role != ClassD` | eşit değildir |
| `score > 3`, `>=`, `<`, `<=` | büyüktür, en az, küçüktür, en fazla |
| `player.Role in [ClassD, Scientist]` | şunlardan biri |
| `player.Role not in [ClassD, Scientist]` | şunlardan hiçbiri değil |
| `names contains "Steve"` | liste onu içeriyor ya da yazının içinde geçiyor |
| `a and b`, `a or b`, `not a` | ikisi de, en az biri, tersi. `ve`, `veya`, `değil` de olur. |

## Hesaplama

`+ - * / % ^` ve parantezler. `"Score: " + score` yazıları birleştirir. `player.Position + vec(0, 2, 0)` oyuncunun iki metre yukarısıdır.

`score > 10 ? "many" : "few"` ikisinden birini seçer. `attacker.Nickname ?? "nobody"`, birincisi boşsa ikincisini kullanır.

## İçinde değer olan yazılar

Yazı alanlarına süslü parantez içinde değer yazabilirsin:

```
{player.Nickname} has {money} coins. Round time: {roundTime:mm:ss}
```

İki noktadan sonra biçim gelir: `{hp:0}` ondalıksız, `{speed:0.0}` tek ondalıklı, `{seconds:m:ss}` saat gibi. Gerçek bir süslü parantez için `{{` yaz. `<color=red>` ve `<size=30>` gibi oyun etiketleri her zamanki gibi çalışır.

## Fonksiyonlar

**▾** düğmesi hepsini açıklamalarıyla gösterir. En çok kullanılanlar:

| Fonksiyon | Ne verir |
|---|---|
| `random(1, 6)` | 1 ile 6 arasında bir tam sayı. Ondalıklı sayı verirsen ondalıklı sayı gelir. |
| `chance(25)` | Dörtte bir ihtimalle evet. |
| `distance(player, this)` | İki şey arasındaki mesafe (metre). |
| `count(scps)` | Listede kaç tane olduğu. |
| `pick(alive)` | Listeden rastgele biri. |
| `where(alive, x => x.Health < 50)` | Sadece kurala uyanlar. `x` onlardan birini temsil eder. |
| `best(everyone, x => money[x])` | Sayısı en büyük olan. `least` ise en küçük olanı verir. |
| `without(everyone, [player])` | Bazıları çıkarılmış liste. |
| `map(alive, x => x.Nickname)` | Her birinden bir şey alır. |
| `join(names, ", ")` | Listeyi tek bir yazıda birleştirir. |
| `clamp(value, 0, 100)` | Sayıyı iki sınır arasında tutar. |
| `clock(75)` | `1:15` |
| `bar(hp, 100, 10)` | HUD için `███░░░░░░░`. |
| `hue(roundTime * 40)` | Gökkuşağı boyunca dönen bir renk. |

## Hatalar

Stüdyo sen yazarken kontrol eder. Kırmızı bir satır neyin yanlış olduğunu söyler ve elinden geliyorsa doğru yazımı bir düğme olarak sunar. Hatalı bir olay sunucuda kapalı kalır. Diğerleri çalışmaya devam eder.
