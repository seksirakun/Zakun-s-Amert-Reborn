# Yapabileceğin şeyler

[Kılavuz](index.md) · [Stüdyo](studio.md) · [Değerler](values.md) · [Tanımlar](definitions.md) · [Paketler](packages.md) · [Bütün bloklar](blocks.md) · [Geliştiriciler](developers.md)

Objelerdeki mantığın yanında, bir schematic ya da paket kendi eşyalarını, rollerini, komutlarını ve daha fazlasını da getirebilir. Bunları stüdyodaki **+ Ekle…** düğmesinden ya da **GameObject > ZAMERT Nextgen** menüsünden eklersin. Her biri tek bileşenli boş bir objedir; bileşeni Inspector'da doldurursun. **Kimlik** (id), blokların ve komutların kullandığı addır; boş bırakırsan objenin adı kullanılır.

Bir şeye kendine özgü bir davranış vermek için Inspector'ındaki **Mantık ekle (bloklar)** düğmesine bas. Bir eşyanın, rolün, komutun, menünün, bölgenin ya da NPC'nin mantığında o şeyle ilgili olaylar bulunur: *Eşya kullanılınca*, *Komut kullanılınca*, *Oyuncu bölgeye girince*.

## Özel eşya

Bir oyun eşyasından yapılan, kendi adı, görünüşü ve kuralları olan eşya. Ayarlayabileceklerin: nasıl göründüğü, boyutu, yerde parlaması, alınınca ya da ele alınınca gösterilecek mesajlar, kullanınca yalnızca bloklarında yazanın mı olacağı, kaç kez kullanılabileceği, hasar çarpanı, şarjör kapasitesi, sınırsız mermi, yere atılıp atılamayacağı, SCP-914'ün onu değiştirip değiştirmeyeceği, raunt başına kaç tane olacağı, hangi rollerin alabileceği ve nerede çıkacağı (bir oda, bir bölge, bir nokta, bir dolap ya da başka bir eşyanın yerine).

## Özel rol

Kendi canı, kalkanları, boyutu, adının altındaki yazısı, eşyaları, mermisi ve etkileri olan bir rol. Bloklarla ve komutlarla verilebilir; ya da raunt başında veya takviye dalgalarında, bir olasılık, bir üst sınır ve en az oyuncu sayısı belirleyerek kendiliğinden dağıtılabilir. Kuralları: nelere dokunabileceği, kime zarar veremeyeceği, kaçıp kaçamayacağı.

## Komut

Oyuncuların oyun konsoluna (`.name`), yöneticilerin Remote Admin'e ya da sunucu konsoluna yazdığı bir komut. Girdi isteyebilir (kelime, sayı, oyuncu, eşya, rol), yetki gerektirebilir ve bekleme süresi olabilir. Mantığı girdileri adlarıyla okur.

## Ayar menüsü ve tuşlar

Oyun ayarlarındaki **Server-specific** sekmesinde görünen düğmeler, kaydırıcılar, listeler, yazı kutuları ve tuşlar. Tuş kaydı, oyuncunun klavyesinden bir tuşa basarak bir şey yapmasını sağlar; oyuncunun tuşu ayarlarından bir kez ataması gerekir.

## HUD yazısı

Ekranda kalan bir yazı; yüksekliğini ve tarafını sen seçersin, içine değer de koyabilirsin (`{player.Nickname}`, `{money}`). Herkese gösterebilir ya da bloklarla gösterip gizleyebilirsin. **Sadece şu durumda** alanı, koşulu sağlamayan oyunculardan yazıyı gizler.

**Görünüm** neye benzeyeceğini belirler. *Düz yazı* bir ipucudur. *Başlıklı kutu*, *Çubuk* ve *Tablo* ise yeri, genişliği, rengi ve arka planı olan [panellerdir](game15.md): kutunun başlığı ve yazısı vardır, çubuğun **Doluluk** alanında 0 ile 100 arasında bir sayı bulunur, tablonun her satırı ayrı satıra yazılır ve sütunlarının arasına dikey çizgi konur.

## Bölge ve nokta

**Bölge**, oyuncuların girdiğini, çıktığını ve içinde kaldığını fark eden bir kutu, top ya da silindirdir. Sahnede döndürebilir, boyutlandırabilir ve tutamaçlarından sürükleyebilirsin. **Nokta** ise doğma, ışınlanma ve NPC devriyeleri için adı olan bir konum ve yöndür. Pakette bir odaya göre ölçülebilirler.

## NPC

Adı, rolü, eşyaları ve boyutu olan bir karakter. Durup oyunculara bakabilir, noktalar arasında yürüyebilir ya da kendi başına gezebilir, bir oyuncuyu takip edebilir; onunla **E** ile konuşulabilir; hasar alıp almayacağını ve bir süre sonra geri gelip gelmeyeceğini de ayarlayabilirsin.

Karakterler duvarların etrafından dolaşır ve merdivenleri çıkarak yollarını kendileri bulur, yollarındaki kapıları da açar: varsayılan olarak yalnızca kart istemeyen kapıları, istersen bütün kapıları ya da hiçbirini. NPC'ler oyuncu sayılmaz; bu yüzden raunt başlatmazlar ve rauntu sürdürmezler.

## Lobi

Raunt başlamadan önce bir modun kendi bekleme odası olabilir: **Bekleme ekranını göster ya da gizle**, bir noktaya **Oyuncuları kendi lobime al** ve `inLobby`, `lobbyTime`, `lobbyGuests` değerleri. Raunt başlayınca oyuncular kendiliğinden oyuna geri verilir.

## SCP-914 tarifi ve ganimet tablosu

**Tarif**, SCP-914'ün bir eşyadan ne yapacağını söyler; birden çok sonuç için ağırlık verebilirsin. **Ganimet tablosu**, eşyaları olasılıklarıyla listeler; *Ganimet ver* ve *Ganimeti yere bırak* blokları bunu kullanır.

## Proje ayarları

Her schematic ya da paket, sunucu sahipleri için ayarlar taşıyabilir (bir sayı, bir yazı, evet/hayır). Bunlar sunucuda bir dosyaya yazılır, böylece Unity olmadan değiştirilebilir. Script onları değişken gibi okur.
