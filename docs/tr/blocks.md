# Bütün bloklar

[Kılavuz](index.md) · [Hızlı başlangıç](quickstart.md) · [Modlar](mods.md) · [Tarifler](cookbook.md) · [Stüdyo](studio.md) · [Değerler](values.md) · [Tanımlar](definitions.md) · [Paketler](packages.md) · [Paneller ve SCP:SL 15.0](game15.md) · [Bütün bloklar](blocks.md) · [Komutlar ve ayarlar](commands.md) · [Geliştiriciler](developers.md)

Stüdyonun sunduğu her şey. Adlar stüdyodaki gibidir. Sunucunun blok listesinden üretildi.

## Bloklar

### Değişkenler

| Blok | Alanlar | Ne yapar |
|---|---|---|
| **Değer ata** | Neyi, Yeni değer | Bir değişkeni ya da özelliği değiştirir, örneğin puan ya da player.Health. Yeni bir isim geçici değişken açar. |
| **Listeden çıkar** | Liste değişkeni, Ne | Değere eşit olan bütün elemanları çıkarır. |
| **Listeye ekle** | Liste değişkeni, Ne, Bir kez | Aynı şey listeye iki kez girmesin istiyorsan 'bir kez' seçeneğini aç. |
| **Listeyi boşalt** | Liste değişkeni | İçindeki her şeyi çıkarır. |
| **Sayıya ekle** | Sayı, Miktar | Eksi bir miktar çıkarır. |

### Bu olay

| Blok | Alanlar | Ne yapar |
|---|---|---|
| **Olaya izin ver** |  | Daha önceki bir scriptin iptalini geri alır. *(gelişmiş)* |
| **Olayı iptal et** |  | Oyunun yapmak üzere olduğu şeyi durdurur. Her Bekle bloğundan önce gelmeli. |

### Harita objeleri

| Blok | Alanlar | Ne yapar |
|---|---|---|
| **Animasyon oynat** | Obje, Animasyon, Hız | Bu adlı animasyonu baştan oynatır. Animatör objede ya da içinde aranır. Ad Unity'dekiyle tıpatıp aynı yazılmalı. |
| **Animatör değeri ayarla** | Obje, Ad, Değer | Objedeki ya da içindeki animatörün bir değerini değiştirir. Tetikleyiciye değer gerekmez; evet-hayır değerinde boş, evet demektir. |
| **Bir oyuncuya ya da objeye bağla** | Obje, Şuna, Fark, Onunla dönsün | Obje, oyuncuyu ya da objeyi bu uzaklıkta takip eder. 'Onunla dönsün' lider dönünce objeyi ve farkı da döndürür. Oyuncu ölünce ya da çıkınca bırakır. |
| **Işık oluştur** | Konum, Renk, Parlaklık, Menzil (metre), Kalma süresi (saniye) | Her yöne ışık veren bir lamba yapar ve geri verir. 0 saniye proje bitene kadar bırakır. |
| **Işık titresin** | Obje, Saniye, Bitene kadar bekle | Işık bozuk bir lamba gibi titrer, sonra eski haline döner. 0 saniye sen durdurana kadar sürer. *(bekleyebilir)* |
| **Işığı değiştir** | Obje, Parlaklık, Renk, Menzil (metre), Saniye, Bitene kadar bekle | Bir ışığın ya da objenin içindeki bütün ışıkların parlaklığını, rengini ve menzilini değiştirir. Aynı kalsın istediğini boş bırak. Parlaklık 0 ışığı kapatır. *(bekleyebilir)* |
| **Noktalar boyunca git** | Obje, Noktalar, Hız (saniyede metre), Sona gelince, Gittiği yöne baksın, Bitene kadar bekle | Önce ilk noktaya, sonra sıradakine gider. Noktalar konum, obje ya da oyuncu olabilir: [point("a"), point("b")]. 'Döngü' baştan başlar, 'Gidip gel' sonda geri döner. Beklemek sadece 'Bir kez' için anlamlı. *(bekleyebilir)* |
| **Obje oyuncuya baksın** | Obje, Oyuncu, Sadece yana | Objenin ön yüzü (mavi ok) sen durdurana kadar oyuncuya döner. 'Sadece yana' objeyi dik tutar. |
| **Obje yanıp sönsün** | Obje, Kez, Her biri kaç saniye, Bitene kadar bekle | Obje kaybolup yeniden görünür; her biri bu kadar saniye sürer. 0 kez sen durdurana kadar sürer. Sonunda görünür kalır. *(bekleyebilir)* |
| **Objenin bütün hareketini durdur** | Obje | Hareket etmeyi, dönmeyi, boyutlanmayı, sürekli dönmeyi, yolculuğu, takibi, bakmayı, yanıp sönmeyi, boyanmayı ve titremeyi durdurur. Obje o anki haliyle kalır. |
| **Objenin yazısını değiştir** | Obje, Yazı | Bir Yazı objesinin gösterdiğini değiştirir. Objenin içindekilerde de çalışır. |
| **Objeyi boya** | Obje, Renk, Saniye, Bitene kadar bekle | Objenin ya da içindeki her şeyin rengini bu renge doğru değiştirir. Işıkların rengi de değişir. *(bekleyebilir)* |
| **Objeyi boyutlandır** | Obje, Boyut, Saniye, Hareket biçimi, Bitene kadar bekle, Mevcut boyutla çarp | Objenin ve içindekilerin boyutunu değiştirir. 'Çarp' açıksa sayılar mevcut boyutun katı olarak kullanılır: 2 iki katına çıkarır. *(bekleyebilir)* |
| **Objeyi döndür** | Obje, Saniyede derece, Eksen, Eksen yönü | Sen durdurana kadar döner. Hız 0 olursa durur. 0, 1, 0 ekseni dik eksende döndürür; ters yöne çevirmek için eksi hız kullan. |
| **Objeyi gizle** | Obje | Objeyi ve içindekileri görünmez ve katı olmayan yapar. Gizli obje kullanılamaz, ona bakılmış sayılmaz. Göster ile geri gelir. |
| **Objeyi göster** | Obje | Objeyi ve içindekileri yeniden görünür yapar; gizlenmeden önce katıysa yeniden katı olur. |
| **Objeyi katı yap ya da katılığı kaldır** | Obje, Katı | Katı objeler oyuncuları ve kurşunları durdurur; diğerlerinin içinden geçilir. Objenin içindekilerde de çalışır. |
| **Objeyi kaydır** | Obje, Kaydırma, Saniye, Hareket biçimi, Bitene kadar bekle, Ölçü yönü | Objeyi bu kadar metre kaydırır. 'Kendi yönü' objenin baktığı yöne göre ölçer. Yeni bir kaydırma çalışanın yerini alır; objenin içindekiler onunla gider. *(bekleyebilir)* |
| **Objeyi kopyala** | Obje, Konum, Açı | Objenin içindekilerle birlikte bir kopyasını yapar ve geri verir, böylece saklayabilirsin. Şekiller, ışıklar ve yazılar kopyalanır, gizli olanlar gizli kalır; kapılar, eşyalar ve etkileşimler kopyalanmaz. Konum ve açı boşsa aslınınki kullanılır. |
| **Objeyi onar** | Obje, Geri verilecek can | Vurulabilen bir objeye can geri verir, en çok tam canına kadar. 0 tamamen onarır, kırılmışsa da. Hiçbir şeyin vurmadığı objenin onarılacak canı yoktur. |
| **Objeyi sil** | Obje | Objeyi ve içindeki her şeyi siler. Oyuncular, odalar ve tesisin kapıları bu şekilde silinemez. |
| **Objeyi çevir** | Obje, Derece, Saniye, Hareket biçimi, Bitene kadar bekle, Ölçü yönü | Objeyi bu derece kadar çevirir: birincisi öne-arkaya eğilme, ikincisi sağa-sola dönme, üçüncüsü yuvarlanma. 360 tam bir turdur. *(bekleyebilir)* |
| **Objeyi şu açıya çevir** | Obje, Açı, Saniye, Hareket biçimi, Bitene kadar bekle, Ölçü yeri | Objeyi derece olarak verilen açıya ya da başka bir objenin, oyuncunun, odanın döndüğü yöne çevirir. 'Üst objeye göre' içinde durduğu objeden ölçer. *(bekleyebilir)* |
| **Objeyi şuraya götür** | Obje, Konum, Saniye, Hareket biçimi, Bitene kadar bekle, Ölçü yeri | Objeyi bir konuma ya da başka bir objenin, oyuncunun, odanın bulunduğu yere götürür. 'Üst objeye göre' içinde durduğu objeden ölçer. *(bekleyebilir)* |
| **Takip ettiği şeyden ayır** | Obje | Objenin oyuncuyu ya da objeyi takip etmesini durdurur. Olduğu yerde kalır. |
| **Yazı oluştur** | Yazı, Konum, Açı, Boyut, Kalma süresi (saniye) | Havada duran bir yazı yapar ve geri verir; sonra 'Objenin yazısını değiştir' ile değiştirebilirsin. 0 saniye proje bitene kadar bırakır. |
| **Şekil oluştur** | Şekil, Konum, Açı, Boyut, Renk, Katı, Kalma süresi (saniye) | Basit bir şekil yapar ve geri verir, böylece saklayabilirsin. Boyut metre cinsinden gerçek genişlik, yükseklik ve derinliktir. Düzlem yatık durur, dörtgen öne bakar. 0 saniye proje bitene kadar bırakır. |

### Oyuncular

| Blok | Alanlar | Ne yapar |
|---|---|---|
| **Adın altında bir yazı göster** | Oyuncular, Yazı | Oyuncuya bakan herkes görür. Kaldırmak için boş bırak. Oyun bazı biçim etiketlerine izin vermez. |
| **Başka bir rol gibi göster** | Oyuncular, Görünüşü, Saniye | Diğerleri o rolün modelini görür. Oyuncu gerçek rolünde kalır ve kendini normal görür. 0 saniye; sen geri alana, oyuncu ölene ya da yeni bir rol alana, raunt bitene veya bu proje durana kadar sürer. |
| **Bir bölgenin rastgele odasına ışınla** | Oyuncular, Bölge | Her oyuncu kendi rastgele odasına gider. |
| **Bir noktaya ışınla** | Oyuncular, Nokta, Baktığı yöne çevir | Noktalar Unity'de yerleştirdiklerindir. Oyuncuyu noktanın baktığı yöne de çevirebilir. |
| **Bir odaya ışınla** | Oyuncular, Oda | Oda birden fazla varsa biri seçilir. Haritada böyle bir oda yoksa bir şey olmaz. |
| **Bir yere bakacak şekilde çevir** | Oyuncular, Yer | Yer bir oyuncu ya da obje de olabilir. |
| **Bir yere ışınla** | Oyuncular, Yer, Zeminde dursun | Yer bir oyuncu, obje ya da oda da olabilir. Yer yoksa, örneğin ölü bir oyuncu ise, bir şey olmaz. |
| **Boyutu değiştir** | Oyuncular, Boyut, Genişlik | 1 normal, 2 iki kat büyük demektir. Genişlik 0 ise genişlik boyutla birlikte değişir. Yeniden değiştirene kadar, yeniden doğunca da sürer. |
| **Bypass modunu aç ya da kapat** | Oyuncular, Açık | Bypass modunda her kapı oyuncu için açılır. |
| **Canı ayarla** | Oyuncular, Can, En yüksek can | Birini daha dayanıklı yapmak için yeni bir en yüksek can da ver. En yüksek canda 0 şimdiki değeri korur. Can en az 1 olur, öldürmek için Öldür bloğunu kullan. |
| **Dayanıklılığı ayarla** | Oyuncular, Yüzde | 100 dolu, 0 boş demektir ve oyuncu koşamaz. |
| **Doğma noktasına gönder** | Oyuncular | Rolü baştan başlatır, yani can dolar. Ölü oyuncular geri getirilmez. |
| **Duvarlardan geçmeyi aç ya da kapat** | Oyuncular, Açık | Açıkken oyuncu uçar ve duvarlardan geçer; o andan sen kapatana ya da rolü değişene kadar. |
| **Görünen adı değiştir** | Oyuncular, Ad | Herkes bu adı oyuncunun üstünde görür. Gerçek adı tekrar göstermek için boş bırak. |
| **Hume kalkanını ayarla** | Oyuncular, Hume kalkanı | Hume kalkanı SCP'leri korur. Miktar yüksekse en yüksek değer de büyür. |
| **Kalkan ver** | Oyuncular, Kalkan, Saniyedeki kayıp, Emdiği hasar (%) | Kalkan, candan önce hasar alır. Saniyedeki kayıp 0 ise bitene kadar kalır. |
| **Kelepçeli oyuncuları serbest bırak** | Oyuncular |  |
| **Kılığı kaldır** | Oyuncular |  |
| **Oyunculara hasar ver** | Oyuncular, Hasar, Sebep, Saldıran | Saldıran yoksa sebep ölüm ekranında görünür. Saldıran varsa ölüm onun sayılır ve sunucunun dost ateşi kuralları geçerlidir. |
| **Oyuncuları dondur** | Oyuncular, Saniye | Yürüyemezler ama etrafa bakabilirler. 0 saniye, sen çözene kadar dondurur. |
| **Oyuncuları görünmez yap** | Oyuncular, Saniye | Diğer oyuncular onları göremez. 0 saniye, tekrar görünür yapana kadar sürer. |
| **Oyuncuları it** | Oyuncular, Yön, Güç | Güç saniyedeki metredir; 8 belirgin bir itiştir. Duvarlar itişi durdurur. |
| **Oyuncuları iyileştir** | Oyuncular, Can | Oyuncunun en yüksek canını geçmez. |
| **Oyuncuları kelepçele** | Oyuncular, Kelepçeleyen, Eşyalarını bıraktır | Kelepçeli oyuncu eşya kullanamaz; SCP'ler kelepçelenemez. 'Kelepçeleyen' olarak bir düşman verirsen gerçek bir kelepçeleme olur: eşyalar düşer, kaçış o tarafa sayılır ve aralarında 90 metreden fazla olursa kelepçe açılır. |
| **Oyuncuları tekrar görünür yap** | Oyuncular |  |
| **Oyuncuları zıplat** | Oyuncular, Güç | Güç 0 ise normal zıplama olur. Yüksek değerler daha yükseğe zıplatır. |
| **Oyuncuları öldür** | Oyuncular, Sebep | Sebep ölüm ekranında görünür. |
| **Oyuncuların dondurmasını çöz** | Oyuncular |  |
| **Rolü değiştir** | Oyuncular, Rol, Doğma noktasına git, Başlangıç eşyalarını al | Kendi yaptığın bir rol için 'Özel rol ver' bloğunu kullan. |
| **Rozeti değiştir** | Oyuncular, Yazı, Renk | Rozet, oyuncu listesinde adın yanındaki renkli yazıdır. Oyun içinde < > [ ] kullanılmasına izin vermez; bunlar normal parantez olur. Kendi rozetlerini geri vermek için yazıyı boş bırak. |
| **Yerçekimini değiştir** | Oyuncular, Güç | 1 normal, 0.3 süzülme, 0 hiç çekmez, eksi bir sayı yukarı çeker. Yeniden değiştirene kadar, yeniden doğunca da sürer. |
| **Yürüme hızını değiştir** | Oyuncular, Yüzde, Saniye | 100 normal, 150 bir buçuk kat hızlı, 50 yarı hız, 0 durdurur. 0 saniye, ölene kadar sürer. Bu bloğun önceki hız değişikliklerinin yerini alır. |
| **Ölümsüzlük modunu aç ya da kapat** | Oyuncular, Açık | Ölümsüzlük modunda oyuncuya hiçbir şey zarar veremez. |
| **Özel rol ver** | Oyuncular, Rol | Kendi yaptığın bir rolü seç. ClassD gibi normal bir rol de olur. |
| **İki oyuncunun yerini değiştir** | Birinci oyuncu, İkinci oyuncu |  |

### Envanter

| Blok | Alanlar | Ne yapar |
|---|---|---|
| **Bir eşyayı ele al** | Oyuncular, Eşya | Oyuncuda eşya varsa çalışır. Eşyayı boş bırakırsan her şey kaldırılır ve eller boş olur. |
| **Cephane ekle** | Oyuncular, Cephane, Mermi | Oyuncunun zaten sahip olduğuna ekler. Eksi bir sayı mermi alır. |
| **Cephaneyi ayarla** | Oyuncular, Cephane, Mermi | Oyuncunun taşıdığı mermi sayısı; silahın içindekiler sayılmaz. |
| **Eldeki eşyayı bırak** | Oyuncular |  |
| **Envanteri geri ver** | Oyuncular, Önce şimdikileri al | 'Envanteri hatırla' ile kaydedileni geri verir. Kaydı olmayan oyuncularda bir şey olmaz. Sığmayanlar yere düşer. |
| **Envanteri hatırla** | Oyuncular, Sonra her şeyi al | Mini oyunlar için: şimdi kaydet, sonra 'Envanteri geri ver' ile geri ver. Silahlar içindeki mermiyi ve eklentilerini, şeker çantası da şekerlerini korur. Proje durunca, raunt yeniden başlayınca ya da oyuncu çıkınca unutulur. |
| **Eşya ver** | Oyuncular, Eşya, Adet, Envanter doluysa | Cephane oyuncunun cephanesine eklenir, her adet için bir kutu. 'Envanter doluysa' yer yoksa ne olacağını belirler. Kaç eşya verildiğini geri verir. |
| **Eşyaları al** | Oyuncular, Eşya, Adet | Eşyalar yok olur. Cephanede adet, mermi sayısıdır. Kaç tane alındığını geri verir. |
| **Her şeyi al** | Oyuncular, Cephaneyi de al | Bütün eşyaları ve istersen bütün cephaneyi de alır. |
| **Her şeyi bıraktır** | Oyuncular | Eşyalar ve cephane oyuncunun durduğu yere düşer. |
| **Özel kartlı kart ver** | Oyuncular, Ad, Containment seviyesi, Cephanelik seviyesi, Yönetim seviyesi, Kart rengi, Seviye rengi, Yazı rengi, Sahip, Etiket | Seviyeler 0 (yok) ile 3 arasındadır. Renkler #FF8800 gibi yazılabilir. Sahip boşsa oyuncunun adı yazılır. Envanter doluysa bir şey olmaz. |
| **Şeker ver** | Oyuncular, Şeker | Şeker SCP-330 şeker çantasına girer. Yer varsa oyuncuya çanta da verilir. |

### Durum etkileri

| Blok | Alanlar | Ne yapar |
|---|---|---|
| **Bir etkiyi kaldır** | Oyuncular, Etki |  |
| **Bütün etkileri kaldır** | Oyuncular | İyi ve kötü bütün etkiler gider. Dondurma, görünmezlik ve hız değişikliği de biter. |
| **Etki ver** | Oyuncular, Etki, Güç, Saniye | Güç 1 ile 255 arasındadır; ne işe yaradığı etkiye göre değişir. 0 saniye, oyuncu ölene kadar sürer. Etkiyi tekrar vermek eskisinin yerini alır. |
| **Oyuncuların çevresini çiz** | Oyuncular, Renk, Saniye, Duvarların arkasından, Kim görsün, Kalınlık, Vücudu doldur, Ad | Vücudun çevresinde renkli bir çizgi; istersen duvarların arkasından da görünür. Oyuncu rol değiştirince de kalır. |
| **Yerdeki eşyanın çevresini çiz** | Yerdeki eşya, Renk, Saniye, Duvarların arkasından, Kim görsün, Kalınlık, Eşyayı doldur, Ad | Yerde duran eşyanın çevresinde renkli bir çizgi; istersen duvarların arkasından da görünür. Biri eşyayı alınca kaybolur. |
| **Çizgiyi kaldır** | Oyuncular, Ad, Yerdeki eşya | Sadece bu projenin çizgileri. Boş ad hepsini kaldırır. Yerdeki bir eşya verirsen onun çizgisi de gider. |

### Hasar ve patlamalar

| Blok | Alanlar | Ne yapar |
|---|---|---|
| **Bir alandaki herkese hasar ver** | Yer, Yarıçap (metre), Hasar, Uzaklaştıkça azalsın, Sebep, Saldıran | NPC'ler de dahil orada olan herkese zarar verir. Azalarak seçilirse hasar ortada tam olur, kenara doğru azalır. Duvarlar engellemez. Kaç kişinin hasar aldığını geri verir. |
| **Bomba fırlat** | Nereden, Yön, Tür, Hız, Fitil saniyesi, Fırlatan | Hız saniyedeki metredir. 0 saniye, bombanın normal fitil süresini kullanır. Öldürmeler fırlatanın sayılır ve dost ateşi kuralları geçerlidir; fırlatan yoksa kimse korunmaz. |
| **Ceset yerleştir** | Yer, Rol, Ad, Sebep, Dönüş (derece) | Biri cesedi incelediğinde sebep görünür. Her rol ceset bırakmaz. |
| **Flaş patlat** | Yer | Hemen patlayan bir flaş bombası. Onu görebilen herkesi, en çok da ona bakanları kör eder. |
| **Patlama yap** | Yer, Hasarlı, Saldıran | Kapılara da zarar veren bir el bombası patlaması. Hasarsızsa sadece patlama gibi görünür ve duyulur. Saldıran verirsen öldürmeler onun sayılır ve sunucunun dost ateşi kuralları geçerli olur; vermezsen kimse korunmaz. |
| **Tehlike yerleştir** | Yer, Tür, Boyut, Saniye | Tantrum SCP-173'ün balçığıdır, sinkhole oyuncuları yavaşlatır, amnezi bulutu SCP-939'unkidir. Verilen saniye kadar durur, 0 ise proje durana kadar. Boyut 2 iki kat uzağa etki eder. |
| **Vuruş işareti göster** | Oyuncular, Boyut | Nişancıya bir şeye vurduğunu söyleyen ekrandaki küçük artı işareti. Boyut 1 normaldir. |

### Mesajlar ve HUD

| Blok | Alanlar | Ne yapar |
|---|---|---|
| **Duyuru göster** | Oyuncular, Yazı, Saniye, Öncekileri sil | Ekranın üstündeki büyük mesaj. Ekranda duran duyuruları kaldırmak için 'Öncekileri sil' seçeneğini aç. |
| **Duyuruları kaldır** | Oyuncular | Ekranda kalan bütün duyuruları kaldırır. |
| **Ekranda yazı göster** | Oyuncular, Yazı, Yükseklik, Hizalama, Boyut, Saniye, Ad | HUD öğesi olmadan yazı. Aynı adla yeni bir yazı göstermek eskisinin yerine geçer, boş yazı onu kaldırır. |
| **Ekrandaki yazıyı kaldır** | Ad, Oyuncular | Bu projenin gösterdiği yazılar ve geri sayımlar için çalışır. Kaldırılan geri sayım sinyalini göndermez. |
| **Geri sayım başlat** | Oyuncular, Saniye, Yazı, Sonunda sinyal, Yükseklik, Hizalama, Boyut, Ad | Kalan süreyi gösterir ve 0 olunca sinyali bir kez gönderir. Aynı adla başlatmak eskisinin yerine geçer. |
| **HUD öğesini gizle** | HUD öğesi, Oyuncular | Her zaman açık olarak ayarlanmış öğeleri de gizler. |
| **HUD öğesini göster** | HUD öğesi, Oyuncular | Projenin HUD listesinde yaptığın öğeyi gösterir. Sen gizleyene kadar kalır. 'Ne zaman görünür' koşulu yine geçerlidir. |
| **HUD öğesinin yazısını değiştir** | HUD öğesi, Yazı, Oyuncular | Yazı şimdi hesaplanır ve proje duruncaya kadar öyle kalır. Boş bırakırsan ilk yazı geri gelir. |
| **Oyuncunun kendi tuşuyla ipucu göster** | Oyuncular, Yazı, Tuş, Saniye | Yazıdaki [key], oyuncunun bu menü öğesi için seçtiği tuş olur; böylece ipucu herkes için doğru olur. İpucu ekrandayken HUD kenara çekilir. |
| **Oyuncunun konsoluna yaz** | Oyuncular, Yazı, Renk | Oyuncu konsolu Escape'in altındaki tuşla açar. |
| **İpucu göster** | Oyuncular, Yazı, Saniye | HUD yoksa yeni ipucu öncekinin yerine geçer. HUD varken en yeni üç ipucu alt alta görünür. |

### Ekran panelleri

| Blok | Alanlar | Ne yapar |
|---|---|---|
| **Bildirim göster** | Oyuncular, Yazı, Başlık, Saniye, Renk, Yer | Belirip kaybolan küçük bir kutu. Birkaç tanesi alt alta durur, beşten fazla olunca en eskisi gider. |
| **Büyük başlık göster** | Oyuncular, Başlık, Alt satır, Saniye, Renk, Yazı boyutu | Ekranın üst ortasında belirip kaybolan büyük harfler ve altında daha küçük bir satır. |
| **Ekranı geri aç** | Oyuncular, Saniye | Bu projenin karartmasını bitirir. |
| **Ekranı karart** | Oyuncular, Renk, Kapanma süresi, Kapalı kalma süresi, Açılma süresi | Bütün ekran yavaşça tek renge döner ve geri gelir. Oyuncuları taşırken işe yarar. 0 saniye olursa 'Ekranı geri aç' bloğuna kadar kalır. |
| **Panel göster** | Oyuncular, Başlık, Yazı, Yer, Saniye, Renk, Yazı boyutu, Genişlik, Ad | Başlığı ve yazısı olan bir kutu. Aynı yerdeki paneller alt alta dizilir. Oyuncular bu panelleri oyun ayarlarından kapatabilir. |
| **Paneli değiştir** | Ad, Oyuncular, Yazı, Başlık | Ekranda duran panel ya da tabloda çalışır. Boş başlık, başlığı olduğu gibi bırakır. |
| **Paneli kaldır** | Ad, Oyuncular | Bu projenin panelleri, tabloları, çubukları, başlıkları ve karartmaları için çalışır. Boş ad hepsini kaldırır. |
| **Sinema şeritleri** | Oyuncular, Açık, Renk, Kayma süresi | Film sahnesindeki gibi ekranın üstünden ve altından iki şerit kayar. |
| **Sıralama göster** | Oyuncular, Kimler sıralansın, Değişken, Başlık, Kaç kişi, Yer, Saniye, Renk, Ad | Oyuncuları, oyuncu başına ayrı olan bir değişkene göre en yüksekten başlayarak sıralar. Ekranda durduğu sürece kendini günceller. |
| **Tablo göster** | Oyuncular, Başlık, Satırlar, Yer, Saniye, Renk, Yazı boyutu, Genişlik, Ad | Her satır tablonun bir satırıdır. Sütunların arasına \| koy, örneğin: Leş \| 12. |
| **Çubuk göster** | Oyuncular, Başlık, Yüzde, Yer, Saniye, Renk, Yazı boyutu, Genişlik, Ad | Söylediğin kadar dolu bir çubuk. Sonra 'Çubuğu ayarla' ile değiştir. |
| **Çubuğu ayarla** | Ad, Oyuncular, Yüzde, Başlık | Ekranda duran çubukta çalışır. Boş başlık, başlığı olduğu gibi bırakır. |
| **Çubuğu zamanla doldur** | Oyuncular, Başlık, Saniye, Sonunda sinyal, Başlangıç yüzdesi, Bitiş yüzdesi, Yer, Renk, Yazı boyutu, Genişlik, Ad | Çubuk kendiliğinden ilerler, sonunda kaybolur ve sinyali bir kez gönderir. Bitmeden kaldırırsan sinyal gönderilmez. Başlıktaki [time] kalan süre olur. |

### Ses

| Blok | Alanlar | Ne yapar |
|---|---|---|
| **Bir SCP'nin ölümünü duyur** | SCP, Sebep, Kendi sözlerim | Oyundaki gibi 'SCP numarası … etkisiz hale getirildi' der. Oyuncu hâlâ o SCP iken kullan; gerçek ölümleri oyun kendisi duyurur. SCP olmayan oyuncular için bir şey yapmaz. Peş peşe duyurular tek duyuru olarak söylenir. |
| **Bir objede ses çal** | Obje, Ses, Ses (%), Menzil (metre), Tekrarla, Ad | Ses objeyle birlikte hareket eder ve obje silinince durur. |
| **Bir yerde ses çal** | Konum, Ses, Ses (%), Menzil (metre), Tekrarla, Ad | Menzildeki herkes duyar. Sonra durdurmak ya da sesini değiştirmek için bir ad ver. Yalnızca ses klasöründeki .ogg dosyaları çalışır. |
| **CASSIE ile bir şey söyle** | Kelimeler, Altyazı, Arka plan sesi, Cızırtı, Söylenene kadar bekle | Tesis anonsu. Sadece CASSIE kelime listesindeki kelimeleri söyler; diğer kelimeler atlanır. Altyazıyı kendin yazmazsan kelimelerden yapılır. *(bekleyebilir)* |
| **CASSIE'yi sustur** |  | Söylenmekte olan duyuruyu keser ve bekleyenleri siler. |
| **Sesi durdur** | Ad | Bu adla başlatılan sesi durdurur. Adı boş bırakırsan bu projenin bütün seslerini durdurur. |
| **Sesin seviyesini değiştir** | Ad, Ses (%) | Ses çalarken işe yarar. 0 sesi durdurmadan susturur. |
| **Yalnızca oyunculara ses çal** | Oyuncular, Ses, Ses (%), Tekrarla, Ad | Yalnızca bu oyuncular nerede olursa olsun duyar. Odadaki başkası duymaz. |

### Eşyalar

| Blok | Alanlar | Ne yapar |
|---|---|---|
| **Eldeki eşyayı başka eşyaya çevir** | Oyuncular, Yeni eşya | Eldeki eşya değiştirilir ve yenisi ele alınır. Eli boş olan oyunculara bir şey olmaz. Sonuç ilk oyuncunun yeni eşyasıdır. |
| **Eşya oluştur** | Eşya, Konum, Kaç tane, Fırlat | Yere eşya koyar. Sonuç yapılan ilk eşyadır; hiçbir şey yapılamadıysa, örneğin özel eşyanın raunt sınırı dolduysa, boş olur. |
| **Eşyayı dolaba koy** | Eşya, Yakın, Dolap türü, En uzak | Eşyayı en yakın dolaba koyar; varsa eşyaya uygun göze. Tür, aramayı adı bunu içeren dolaplarla sınırlar; örneğin Pedestal ya da Rifle. Sonuç eşyanın konup konmadığını söyler. |
| **Ganimet ver** | Oyuncular, Ganimet tablosu, Sığmayanı yere bırak | Ganimet tablosundan çeker ve çıkan her şeyi verir. Envantere sığmayanlar istersen oyuncunun ayağının dibine bırakılır. Sonuç verilen ya da bırakılan eşya sayısıdır. |
| **Ganimeti yere bırak** | Ganimet tablosu, Konum, Fırlat | Ganimet tablosundan çeker ve çıkan her şeyi yere koyar. Sonuç bırakılan eşya sayısıdır. |
| **Yerdeki eşyaları sil** | Eşya, Mesafe, Merkez | Yerdeki aynı türden bütün eşyaları siler. Mesafe 0 ise bütün harita demektir. Sonuç silinen eşya sayısıdır. |
| **Yerdeki eşyanın boyutunu değiştir** | Yerdeki eşya, Boyut | 1 normal boyuttur. Oyuncuların yeni boyutu görmesi için eşya yeniden gösterilir. |
| **Yerdeki eşyayı kilitle ya da aç** | Yerdeki eşya, Kilitli | Kilitli eşyayı kilit açılana kadar kimse alamaz. |
| **Yerdeki eşyayı sil** | Yerdeki eşya | Eşyayı tamamen siler. Zaten yoksa bir şey olmaz. |

### Roller

| Blok | Alanlar | Ne yapar |
|---|---|---|
| **Özel rol ver** | Oyuncular, Özel rol | Oyuncu rolün temel rolünü, eşyalarını, boyutunu, etkilerini ve doğuş yerini alır. |
| **Özel rolü al** | Oyuncular | Temel rolleri kalır ama özel boyut, bilgi yazısı ve etkileri gider. Özel rolü olmayanlara dokunulmaz. |

### NPC'ler

| Blok | Alanlar | Ne yapar |
|---|---|---|
| **NPC bir şey söylesin** | NPC, Yazı, Saniye, Duyulma mesafesi | NPC'nin yakınındaki oyuncular yazıyı adıyla birlikte ipucu olarak görür. 'thisNpc' bu scriptin ilgili olduğu NPC'dir. |
| **NPC getir** | NPC | Projedeki bir NPC'yi haritaya koyar. Zaten varsa bir şey olmaz. NPC oyuncu olarak geri verilir. Raunt başlamadıysa başlamasını bekler. *(bekleyebilir)* |
| **NPC kendi başına gezsin** | NPC, Gezsin, Ne kadar uzağa | Kendine yer seçer, yolunu bulup oraya gider, biraz bekler ve devam eder. Mesafe verirsen başladığı yerin yakınında, vermezsen bulunduğu bölümün her yerinde gezer. 'thisNpc' bu scriptin ilgili olduğu NPC'dir. |
| **NPC oluştur** | Ad, Konum, Rol, Özel rol, Kimlik, Ölümsüz, Şu mesafedeki oyunculara dön, Şu mesafeden konuşulabilsin | Yeni bir karakter yapar. Oyuncu olarak geri verilir, saklayıp ona emir verebilirsin. Proje bitince gider. Raunt başlamadıysa başlamasını bekler. *(bekleyebilir)* |
| **NPC oyuncuyu takip etsin** | NPC, Oyuncu, Mesafe | Oyuncunun peşinden yürür ve o kadar uzakta durur. Oyuncu ölünce ya da çıkınca, ya da 'NPC'yi durdur' ile durur. 'thisNpc' bu scriptin ilgili olduğu NPC'dir. |
| **NPC'nin devriyesini başlat ya da durdur** | NPC, Devriye | Sadece devriye noktası olan NPC'ler devriye gezebilir. 'thisNpc' bu scriptin ilgili olduğu NPC'dir. |
| **NPC'nin eline eşya ver** | NPC, Eşya | NPC eşyayı eline alır. Yoksa ona bir tane verilir. 'thisNpc' bu scriptin ilgili olduğu NPC'dir. |
| **NPC'yi ateş ettir ya da saldırt** | NPC, Kez, Aradaki saniye | NPC elindeki silahı baktığı yöne doğru ateşler ya da savurur, mermisi hiç bitmez. 'NPC'yi bir yere baktır' ile birlikte kullan. 'thisNpc' bu scriptin ilgili olduğu NPC'dir. |
| **NPC'yi bir yere baktır** | NPC, Nereye | Dururken oraya bakmaya devam eder. Konumu boş bırakırsan yine oyunculara döner. 'thisNpc' bu scriptin ilgili olduğu NPC'dir. |
| **NPC'yi durdur** | NPC, Devriyeyi de durdur | Yürümeyi ya da takibi bırakıp olduğu yerde durur. 'Devriyeyi de durdur' açıksa devriyeyi yeniden başlatana kadar durur. 'thisNpc' bu scriptin ilgili olduğu NPC'dir. |
| **NPC'yi kaldır** | NPC | NPC'yi haritadan alır. Sonra yeniden getirilebilir. 'thisNpc' bu scriptin ilgili olduğu NPC'dir. |
| **NPC'yi yürüt** | NPC, Nereye, Varana kadar bekle | Duvarların etrafından kendi yolunu bulur, merdiven çıkar ve açabildiği kapıları açar. Yol yoksa gidebildiği kadar gider ve 'NPC takılınca' çalışır. Sonuç, vardıysa evettir (sadece beklerken). 'thisNpc' bu scriptin ilgili olduğu NPC'dir. *(bekleyebilir)* |

### Komutlar

| Blok | Alanlar | Ne yapar |
|---|---|---|
| **Komutu cevapla** | Yazı, Başarılı | Komutu yazan kişinin göreceği cevabı belirler. Herhangi bir beklemeden önce kullan. Kullanmazsan kısa bir onay görür. |

### Bölgeler

| Blok | Alanlar | Ne yapar |
|---|---|---|
| **Bölgeyi aç ya da kapat** | Bölge, Durum | Kapalı bir bölgede kimse yoktur: kimse giremez, 'inZone' hayır der ve içindeki oyuncular çıkmış sayılır. Bölgeler Unity'de kapatılmadıysa açık başlar. |

### Kapılar ve asansörler

| Blok | Alanlar | Ne yapar |
|---|---|---|
| **Asansörleri diğer kata gönder** | Asansörler | Seçmek için elevatorNamed(grup), elevatorsInGroup(grup) ya da allElevators kullan. Zaten hareket eden asansör önce yolunu bitirir. |
| **Asansörleri kilitle** | Asansörler, Saniye | Kilitli asansör çağrılamaz ve kullanılamaz. Saniye 0 olursa sen açana kadar kilitli kalır. |
| **Asansörlerin kilidini aç** | Asansörler | 'Asansörleri kilitle' ile konan kilidi kaldırır. |
| **Kapıları aç** | Kapılar | Seçmek için doorsIn(oda), doorsInZone(bölge), doorNamed(isim), nearestDoor(konum) ya da allDoors kullan. Asansör kapıları asansörleriyle birlikte açılıp kapanır, bu blok onlara dokunmaz. |
| **Kapıları kapat** | Kapılar | Seçmek için doorsIn(oda), doorsInZone(bölge), doorNamed(isim), nearestDoor(konum) ya da allDoors kullan. Asansör kapıları asansörleriyle birlikte açılıp kapanır, bu blok onlara dokunmaz. |
| **Kapıları kilitle** | Kapılar, Saniye, Konum | Kilitli kapıyı kimse açıp kapatamaz: kartla, SCP-079 ile ya da acil açma koluyla da olmaz. Saniye 0 olursa sen açana kadar kilitli kalır. Oyunun ve diğer scriptlerin kilitlerine dokunulmaz. |
| **Kapıları kır** | Kapılar | Sadece oyunda kırılabilen kapılar kırılır, normal kapılar ve kontrol noktaları gibi. Diğerlerine dokunulmaz. |
| **Kapıları onar** | Kapılar | Kırık kapılar yeniden çalışır. |
| **Kapıların durumunu değiştir** | Kapılar | Seçmek için doorsIn(oda), doorsInZone(bölge), doorNamed(isim), nearestDoor(konum) ya da allDoors kullan. Asansör kapıları asansörleriyle birlikte açılıp kapanır, bu blok onlara dokunmaz. |
| **Kapıların kilidini aç** | Kapılar, Her kilidi | 'Kapıları kilitle' ile konan kilidi kaldırır. Oyunun ve diğer scriptlerin kilitlerini de kaldırmak için 'Her kilidi' aç. |
| **Kapının istediği kartı değiştir** | Kapılar, Kart yetkisi | Hiçbiri seçilirse kapı herkese açılır. Birkaçını seçersen onlardan birine sahip kart yeter. |
| **Yeni kapı koy** | Tür, Konum, Dönüş, Kart yetkisi, Açık, Kilitli | Oyundakiler gibi çalışan gerçek bir kapı yapar. Bu projeyle birlikte kaybolur. Sonra açıp kilitlemek için sonucu bir değişkene kaydet. |

### Odalar ve ışıklar

| Blok | Alanlar | Ne yapar |
|---|---|---|
| **Işıkları söndür** | Odalar, Saniye | Seçmek için roomNamed(isim), roomsInZone(bölge), roomAt(konum), randomRoom() ya da allRooms kullan. Saniye 0 olursa sen yakana kadar sönük kalır. |
| **Işıkları titret** | Odalar, Saniye | Seçmek için roomNamed(isim), roomsInZone(bölge), roomAt(konum), randomRoom() ya da allRooms kullan. Işıklar titreyerek söner, o kadar süre karanlık kalır ve titreyerek kendiliğinden geri yanar. |
| **Işıkları yak** | Odalar | Seçmek için roomNamed(isim), roomsInZone(bölge), roomAt(konum), randomRoom() ya da allRooms kullan. |
| **Işıkların normal rengini geri ver** | Odalar | Seçmek için roomNamed(isim), roomsInZone(bölge), roomAt(konum), randomRoom() ya da allRooms kullan. |
| **Işıkların rengini değiştir** | Odalar, Renk | Seçmek için roomNamed(isim), roomsInZone(bölge), roomAt(konum), randomRoom() ya da allRooms kullan. |
| **Odaları kapat ve kilitle** | Odalar, Saniye | Seçmek için roomNamed(isim), roomsInZone(bölge), roomAt(konum), randomRoom() ya da allRooms kullan. Bu sırada odanın kapıları ve asansörleri kullanılamaz. Saniye 0 olursa kapılar 'Kapıların kilidini aç' ile açılana kadar kilitli kalır. |

### Harita ve schematic'ler

| Blok | Alanlar | Ne yapar |
|---|---|---|
| **Dolapları aç ya da kapat** | Dolaplar, Açık | Dolabın bütün gözlerini açar ya da kapatır. Seçmek için lockersIn(oda) ya da allLockers kullan. |
| **Dolapları doldur** | Dolaplar | Bu tür dolabın normalde sahip olduğu eşyaları boş gözlere koyar, raundun eşyaları tükenmiş olsa bile. Dolu gözlere dokunulmaz. |
| **Harita yükle** | Harita | Bir MER haritasını ve içindekileri yükler. Daha önceden yüklü değilse bu proje bitince kaldırılır. Zaten yüklü bir harita yeniden yüklenir. |
| **Harita ışınlayıcısını aç ya da kapat** | Işınlayıcı, Açık | Kapalı ışınlayıcının içinden oyuncular yürüyüp geçer. Bu proje durunca yeniden açılır. |
| **Harita ışınlayıcısının hedefini değiştir** | Işınlayıcı, Hedef | Bu proje durunca eski hedefler geri gelir. |
| **Haritayı kaldır** | Harita | Haritanın oluşturduğu her şeyi kaldırır. Harita yüklü değilse hiçbir şey olmaz. |
| **Jeneratör kapaklarını aç ya da kapat** | Jeneratörler, Açık | Seçmek için generatorsIn(oda) ya da allGenerators kullan. |
| **Jeneratörleri çalıştır ya da durdur** | Jeneratörler, Çalışıyor | Çalıştırılan jeneratör hemen tamamlanmış sayılır. Durdurulursa ilerlemesi baştan başlar. |
| **Jeneratörlerin kilidini aç ya da kilitle** | Jeneratörler, Kilidi açık | Kilitli jeneratörü açmak için oyuncuların kart göstermesi gerekir. |
| **Jeneratörün kalan süresini değiştir** | Jeneratörler, Saniye | Jeneratör, biri üzerinde çalışırken geri sayar, kimse çalışmazken süre yeniden artar. Kalan süreyi generator.RemainingTime ile okuyabilirsin. |
| **Oyun prefab'ı oluştur** | Prefab, Konum, Açı, Boyut | Oyunun hazır bir şeyini adıyla oluşturur (örneğin bir tezgah ya da dolap) ve geri verir. Oyuncular, odalar, asansörler ve eşyalar bu şekilde oluşturulamaz; eşyaların kendi blokları var. |
| **Oyuncuları harita ışınlayıcısına yolla** | Oyuncular, Işınlayıcı | Oyuncuları çıkacakları yere koyar. Aynı kimlikte birden çok ışınlayıcı varsa her oyuncu rastgele birine gider. |
| **Schematic oluştur** | Schematic, Konum, Açı, Boyut | MER klasöründeki bir schematic'i oluşturur ve geri verir; böylece parçalarını bulabilir ya da silebilirsin. Bu proje bitince kaybolur. Olmayan bir ad bildirilir ve hiçbir şey oluşmaz. |
| **Schematic'i sil** | Obje | Bu objenin ait olduğu schematic'i içindekilerle birlikte siler. 'Schematic oluştur' sonucunu ya da schematic("ad") ver. |
| **Silah tezgahlarını aç ya da kapat** | Tezgahlar, Açık | Seçmek için workstationsIn(oda) ya da allWorkstations kullan. |
| **Tesla kapılarını aç** | Kapılar | 'Tesla kapılarını kapat'ı geri alır. Kapıları boş bırakırsan hepsi açılır. |
| **Tesla kapılarını kapat** | Kapılar, Saniye | Kapalı tesla kimseyi çarpmaz. Saniye 0 olursa sen açana kadar kapalı kalır. Kapıları boş bırakırsan hepsi kapanır. |
| **Tesla kapılarını çalıştır** | Kapılar | Çarpmayı bir kez oynatır. Kapıya yakın duran herkes her zamanki gibi zarar görür. Kapıları boş bırakırsan hepsi çalışır. |

### Raunt

| Blok | Alanlar | Ne yapar |
|---|---|---|
| **Bekleme ekranını göster ya da gizle** | Gizli | Oyunun kendi "oyuncular bekleniyor" ekranı. Yerine kendi mesajlarını göstermek için gizle. Bu proje kaldırılınca kendiliğinden geri gelir; her yeni rauntta ekran yine açık başlar, bu yüzden her başlangıçta yeniden gizle. |
| **Lobi geri sayımını değiştir** | Saniye | Sadece lobide, raunt başlamadan önce çalışır. Geri sayım yine en az iki oyuncu bekler. |
| **Lobiyi kilitle** | Kilitli | Lobi kilitliyken geri sayım işlemez ve raunt başlamaz. Raunt bitince ya da bu proje kaldırılınca geri alınır. |
| **Oyuncuları kendi lobime al** | Oyuncular, Nokta, Rol, Zarar görmesin | Sadece raunt başlamadan önce çalışır. Oyuncular rolü alır, noktada belirir ve zarar görmez. Raunt başlayınca bir şey yapmana gerek kalmadan geri verilirler ve herkes gibi rol alırlar. |
| **Oyuncuları oyuna geri ver** | Oyuncular | Oyuncuları raunt başlamadan lobinden çıkarır: yeni bağlanmış oyuncu gibi yine rolsüz kalırlar. Raunt başlarken bu kendiliğinden olur. |
| **Rauntu başlat** |  | Lobi geri sayımını atlar. Raunt zaten başladıysa bir şey yapmaz. |
| **Rauntu bitir** | Kazanan | Bitiş ekranını gösterir ve birkaç saniye sonra rauntu yeniden başlatır. Raunt kilitli olsa bile biter. Görünmesi üç saniyeye kadar sürebilir. Lobide ya da raunt zaten bittiyse bir şey yapmaz. |
| **Rauntu kilitle** | Kilitli | Kilitli raunt, kaç oyuncu kalırsa kalsın kendiliğinden bitmez. 'Rauntu bitir' bloğu yine çalışır. Raunt bitince ya da bu proje kaldırılınca geri alınır. |
| **Rauntu sadece scriptlerim bitirsin** | Açık | Açıkken rauntun normal bitişi (bir tarafın kalmaması) rauntu bitirmez. Oyun modları için kullan ve rauntu 'Rauntu bitir' ile bitir. Raunt bitince ya da bu proje kaldırılınca geri alınır. |
| **Rauntu yeniden başlat** | Hızlı yeniden başlat | Rauntu bitiş ekranı olmadan hemen bitirir. Hızlı yeniden başlatma, oyun izin veriyorsa haritanın yüklenmesini atlar. |

### Takviye dalgaları

| Blok | Alanlar | Ne yapar |
|---|---|---|
| **Bekleyen seyircileri rol olarak getir** | Rol, Özel rol, Konum, Kaç kişi | Sadece yeniden doğabilen seyirciler alınır, rastgele sırayla. Konum yoksa rolün normal doğuş yerinde çıkarlar. Sonuç kaç kişinin geldiğidir. |
| **Dalgaları durdur ya da serbest bırak** | Dalga, Serbest | Durdurulan dalga geri saymaz ve gelmez. Raunt bitince ya da bu proje durunca dalgalar yine serbest olur. |
| **Dalganın hakkını değiştir** | Dalga, Miktar, Nasıl | Bir dalganın gelmesi için en az bir hakkı olmalı. Gelen her dalga bir hak harcar. |
| **Dalgaya kalan süreyi değiştir** | Dalga, Saniye, Nasıl | 'Şuna ayarla' kalan süreyi bu yapar. 'Ekle' uzatır, eksi sayı kısaltır. Süre 0'a gelince dalga gelir. |
| **Dalgayı şimdi getir** | Dalga, Geliş animasyonuyla | Seyirci olarak bekleyen oyuncular dalga olarak gelir. Bekleyen yoksa bir şey olmaz. Sonuç kaç kişinin geldiğidir (animasyonla 0, çünkü sonra gelirler). |
| **Takımın etki puanını değiştir** | Takım, Miktar, Nasıl | Etki puanı, takım iyi gidince artar ve dalgalarına hak kazandırır. Bir dalga ile küçük dalgası aynı puanı paylaşır. |

### Warhead ve dekontaminasyon

| Blok | Alanlar | Ne yapar |
|---|---|---|
| **Blast kapılarını aç** |  | Warhead'in son saniyelerinde kapanan büyük kapılar. |
| **Blast kapılarını kapat** |  | Warhead'in son saniyelerinde kapanan büyük kapılar. |
| **Dekontaminasyona izin ver** |  | 'Dekontaminasyonu durdur'u geri alır. |
| **Dekontaminasyonu durdur** |  | Başlamış olsa bile kapatır. 'Dekontaminasyona izin ver' geri getirir. |
| **Dekontaminasyonu ertele** | Saniye | Bütün programı geriye alır. Negatif sayı yaklaştırır. Dekontaminasyon başladıysa ya da durdurulduysa etkisi olmaz. |
| **Dekontaminasyonu şimdi başlat** |  | Beklemeyi atlar. Hafif koruma bölgesinde kalan herkes erimeye başlar. |
| **Ekranı warhead gibi salla** |  | Warhead patladığında hissedilen sarsıntı, patlama olmadan. |
| **Warhead kolunu oynat** | Açık | Oyuncuların yüzeydeki panelden warhead'i başlatabilmesi için kolun açık olması gerekir. |
| **Warhead'i başlat** | Saniye | Geri sayımı başlatır. Saniye 0 olursa oyunun normal geri sayımı kullanılır. Warhead kilitliyken ya da zaten sayarken bir şey yapmaz. |
| **Warhead'i durdur** | Oyun izin vermese de | Oyun, warhead'in son on saniyesinde ya da kilitliyken durdurulmasına izin vermez. Yine de durdurmak için 'Oyun izin vermese de'yi aç. |
| **Warhead'i hemen patlat** |  | Geri sayımı atlar. Yüzeydeki ve tesisteki herkes her zamanki gibi patlamadan etkilenir. |
| **Warhead'i kilitle** | Kilitli | Kilitli warhead oyuncular tarafından başlatılamaz ya da durdurulamaz. |

### SCP-914

| Blok | Alanlar | Ne yapar |
|---|---|---|
| **SCP-914 düğmesini çevir** | Ayar | Rough eşyaları bozar, Very fine en iyi hale getirir. |
| **SCP-914'ü çalıştır** |  | Giriş odasındaki eşyaları, bir oyuncu anahtarı çevirmiş gibi dönüştürür. Zaten çalışırken bir şey olmaz. |

### SCP yetenekleri

| Blok | Alanlar | Ne yapar |
|---|---|---|
| **SCP-953'ü kılığa sok** | Oyuncular, Rol, Özle öde | SCP-953 olan oyuncularda çalışır. Gerçek hâlini göstermek için SCP-953'ü seç. Sonuç en az birinin değişip değişmediğini söyler. |

### Sunucu

| Blok | Alanlar | Ne yapar |
|---|---|---|
| **Discord mesajı gönder** | Webhook adresi, Mesaj, Görünen ad | Discord kanalına webhook adresiyle mesaj yollar. @everyone gibi etiketler kimseyi çağırmaz. Mesajlar 2000 karakterde kesilir. Ayarlarda AllowWebRequests açık olmalı. |
| **Dost ateşi** | Açık | Açıkken oyuncular kendi takımına zarar verebilir. Raunt bitince ya da schematic veya paket kaldırılınca eski haline döner. |
| **LabAPI metodu çağır** | Metot, Neyin üzerinde | Kendi bloğu olmayan her şey için. Metodu seç, sonra istediklerini doldur. *(gelişmiş)* |
| **Oyuncuları at** | Oyuncular, Sebep | Oyuncuları sunucudan çıkarır. Tekrar girebilirler. Ayarlarda AllowModeration açık olmalı. |
| **Oyuncuları banla** | Oyuncular, Dakika, Sebep | Oyuncuları verilen dakika kadar içeri almaz. Gerçek olmayan oyuncular (dummy) sadece çıkarılır. Ayarlarda AllowModeration açık olmalı. |
| **Oyuncuları sustur** | Oyuncular | Susturulan oyuncuyu sesli sohbette kimse duymaz; susturma kalkana ya da oyuncu çıkana kadar. Ayarlarda AllowModeration açık olmalı. |
| **Sunucu komutu çalıştır** | Komut, Yazıldığı yer | Sunucu sahibi yazmış gibi bir komut çalıştırır, örneğin 'bc 5 Merhaba'. Komutun cevabı bir değişkene kaydedilebilir. Ayarlarda AllowServerCommands açık olmalı. |
| **Sunucu konsoluna yaz** | Yazı | Scriptin ne yaptığını görmek için. |
| **Susturmayı kaldır** | Oyuncular | 'Oyuncuları sustur' ile susturulanlar tekrar konuşabilir. Yöneticilerin verdiği susturmalar kalır. Ayarlarda AllowModeration açık olmalı. |
| **Web isteği gönder** | Adres, JSON, Nasıl, Cevap sinyali, Birlikte gönderilecek oyuncu | Bir web adresiyle arka planda konuşur; oyun beklemez. Sadece https çalışır. Yazı JSON olmalı. Cevap bir sinyali başlatabilir, sinyalin değeri cevap yazısıdır. Ayarlarda AllowWebRequests açık olmalı. |
| **Yönetici sohbetine yaz** | Yazı | Sadece yönetici sohbetini kullanabilen oyuncular görür. |

### Telefonlar ve ses kayıtları

| Blok | Alanlar | Ne yapar |
|---|---|---|
| **Ses kaydı çal** | Yakın | Tesisteki ses kayıtlarından yere en yakın olanı başlatır. Zaten çalıyorsa bir şey olmaz. Sonuç kaydın başlayıp başlamadığını söyler. |
| **Telefonu aç** | Telefon, Açık kalma süresi | Bağlı bir telefonun yanındaki herkes öteki bağlı telefonların yanındakileri duyar. Açık kalma süresi vermezsen oyun bir süre sessizlikten sonra kapatır. |
| **Telefonu kapat** | Telefon | Bu telefonun çalmasını ya da görüşmesini bitirir. Görüşmede tek bir telefon kalırsa oyun onu da kapatır. |
| **Telefonu çaldır** | Telefon | Telefon gerçek bir arama gibi çalar. Üstünde tuşa basan açar. Bir süre sonra kendiliğinden susar. |

### Klasik ZAMERT bileşenleri

| Blok | Alanlar | Ne yapar |
|---|---|---|
| **Can Objesine hasar ver** | Hasar, Obje, Yapan oyuncu | Oyuncu vuruşu gibi çalışır: Can Objesi kırılabilir ve kurulduğu şeyi yapar. Objenin altındaki her şeye de ulaşır. Boş bırakırsan scriptin durduğu obje, yoksa projenin schematic'i kullanılır. |
| **Can Objesini iyileştir** | Can, Obje | Objenin ilk canını geçmez. Kırılmış objeler kırık kalır. Objenin altındaki her şeye de ulaşır. Boş bırakırsan scriptin durduğu obje, yoksa projenin schematic'i kullanılır. |
| **Function Executor fonksiyonu çalıştır** | Fonksiyon, Değerler, Obje, Oyuncu | Schematic'in Function Executor'ındaki bir fonksiyonu çalıştırır ve döndürdüğü değeri verir. Bekleyen fonksiyon bir şey döndürmez. Boş bırakırsan scriptin durduğu obje, yoksa projenin schematic'i kullanılır. |
| **Groovy Noise çalıştır** | Grup ya da id, Obje, Oyuncu | Groovy Noise'ın grup adını ya da id numarasını yaz. Bir gruptaki bütün noise'lar çalışır. Boş bırakırsan scriptin durduğu obje, yoksa projenin schematic'i kullanılır. |
| **Klasik bileşenleri aç ya da kapat** | Tür, Obje, Açık, Grup | Objenin altındaki her şeye de ulaşır. Kapalı bileşen, tekrar açılana kadar oyuncuları yok sayar. Grubu yazarsan sadece o gruptaki bileşenlere ulaşır. |
| **Lua fonksiyonu çağır** | Modül grubu ya da id, Fonksiyon, Obje, Oyuncu | Lua Module'ün grup adını ya da id numarasını yaz. Boş bırakırsan scriptin durduğu obje, yoksa projenin schematic'i kullanılır. |

### Mantık

| Blok | Alanlar | Ne yapar |
|---|---|---|
| **Aynı anda yap** |  | Listeyi yan tarafta çalıştırır. Alttaki bloklar onu beklemez. Geçici değişkenlerin kendi kopyasını alır. |
| **Bekle** | Saniye | Bu çalışmayı duraklatır. Sunucu devam eder. *(bekleyebilir)* |
| **Bekleme süresi** | Saniye, Kime özel (boş = ortak) | Süre dolduysa birinci listeyi, dolmadıysa ikincisini çalıştırır. |
| **Bekleyen çalışmaları durdur** | Hangileri | Hâlâ bekleyen çalışmaları bitirir, örneğin artık tamamlanmaması gereken bir geri sayımı. |
| **Belirli aralıkla yap** | Saniye, Kaç kez (0 = sonsuz) | Yan tarafta tekrarlar. 0 yazarsan 'Burada dur' ya da 'Bekleyen çalışmaları durdur' ile durdurulana kadar sürer. |
| **Burada dur** |  | Bu çalışmayı bitirir, diğerleri sürer. Fonksiyon içinde sadece fonksiyonu bitirir. |
| **Değere göre seç** | Değer | Değeri tutan ilk durumu çalıştırır. |
| **Döngüden çık** |  | İçinde olduğu döngüyü bitirir, altından devam eder. |
| **Eğer** | Koşul | Koşul doğruysa birinci listeyi, değilse ikinci listeyi çalıştırır. |
| **Fonksiyon çalıştır** | Fonksiyon | Bu projedeki bir fonksiyonu çalıştırır ve bitmesini bekler. *(bekleyebilir)* |
| **Grup** | Başlık | Blokları bir başlık altında toplar. Başka bir etkisi yok. |
| **Her oyuncu için** | Oyuncular | İçeride 'player', sırası gelen oyuncudur. |
| **Listedeki her biri için** | Liste, Birinin adı | Blokları her eleman için bir kez çalıştırır. Eleman, seçtiğin isimle kullanılır. |
| **Not** | Yazı | Kendine not. Hiçbir şey yapmaz. |
| **Olana kadar bekle** | Koşul, En fazla bekle (saniye, 0 = sınırsız) | Koşul doğru olunca devam eder. Süre sınırı sonsuza kadar beklemesini önler. *(bekleyebilir)* |
| **Olduğu sürece tekrarla** | Koşul | Koşul doğru kaldıkça tekrarlar. İçine bir Bekle koy, yoksa olabildiğince hızlı döner. |
| **Rastgele birini seç** |  | Seçeneklerden tam birini çalıştırır. Ağırlığı büyük olan daha sık çıkar. |
| **Sadece bir kez** | Kime özel (boş = ortak) | Birinci listeyi rauntta bir kez, ya da oyuncu başına bir kez çalıştırır. |
| **Sinyal gönder** | Sinyal, Birlikte gönderilecek oyuncu, Birlikte gönderilecek değer | Bu isimdeki bütün 'Sinyal gelince' olaylarını başlatır; bu projede ve diğerlerinde. |
| **Sonra yap** | Saniye | Listeyi bir süre sonra çalıştırır, alttaki blokları bekletmez. |
| **Sonuç döndür** | Değer | Fonksiyonu bitirir ve değeri onu çağıran bloğa verir. |
| **Sıradaki tekrara geç** |  | Bu tekrarın kalanını atlar. |
| **Tekrarla** | Kaç kez, Sayaç adı | Listeyi birkaç kez çalıştırır. Sayaç 1'den başlar. |
| **Şansa bağlı** | Yüzde | Bir kez zar atar ve iki listeden birini çalıştırır. |

## Olaylar

### Değişkenler

| Olay | Verdikleri | Ne yapar |
|---|---|---|
| **Değişken değişince** | `player`, `value` | Değer farklı olduktan sonra çalışır. Oyuncu başına değişkenlerde 'player' doludur. |

### Harita objeleri

| Olay | Verdikleri | Ne yapar |
|---|---|---|
| **Obje hareketini bitirince** | `position` | 'Objeyi kaydır', 'Objeyi şuraya götür' ya da 'Noktalar boyunca git' varınca çalışır. Hareket yolda başkasıyla değiştirilirse ya da durdurulursa çalışmaz. |
| **Obje kırılınca** | `player` | Can bittiğinde bir kez çalışır. Obje yerinde kalır, onu sen sil ya da değiştir. 'Objeyi onar' tekrar kırılabilir yapar. Bu objedeki 'Obje vurulunca' zaten can veriyorsa canı 0 bırak; birkaç olay can verirse en büyüğü geçerli. |
| **Obje oyuncuyu geri çevirince** | `player`, `item`, `permission` | Oyuncu objede tuşa bastığında, yeterince yakınsa ama 'Oyuncu objeyi kullanınca'nın istediği izne sahip kart ya da rolü yoksa çalışır. |
| **Obje vurulunca** | `player`, `damage`, `health`, `damageType`, `weapon` | Kurşunlar, patlamalar ve SCP saldırıları katı olduğu sürece ona çarpar. Can 0'dan büyükse hasar kırılana kadar candan düşer ('Obje kırılınca'ya bak); 0 ise asla kırılmaz ve ne olacağına sen karar verirsin. 'damage' değerini değiştirerek daha çok ya da az hasar verdirebilir ya da 0 yapabilirsin. Patlamalar en büyük vuruşlarıyla bir kez sayılır. |
| **Oyuncu etkileşimli bir objede E'yi basılı tutmaya başlarken** | `player`, `interactable` | Bir oyuncu bekleme süresi olan etkileşimli bir objede E'yi basılı tutmaya başladığında olur. İptal edersen basılı tutma başlamaz. |
| **Oyuncu etkileşimli bir objeye bastı** | `player`, `interactable` | Bir oyuncu anında tepki veren (bekleme süresi 0) etkileşimli bir objeye E'ye bastığında olur. Bekleme süreli objeler arama olaylarını kullanır. |
| **Oyuncu etkileşimli objede E'yi erken bıraktı** | `player`, `interactable` | Bir oyuncu etkileşimli objenin bekleme süresi dolmadan E'yi bıraktığında olur. |
| **Oyuncu etkileşimli objede E'yi sonuna kadar basılı tuttu** | `player`, `interactable` | Bekleme süresi dolup işlem başarılı olduğunda olur. |
| **Oyuncu objeden ayrılınca** | `player` | 'Objeye dokununca'nın diğer yarısı. Oyuncu üstünde ölürse de çalışır, ama oyuncu oyundan çıkarsa çalışmaz. |
| **Oyuncu objeden uzaklaşınca** | `player` | Mesafe objenin ortasından ölçülür. Oyuncu yakınında ölürse de çalışır, ama oyuncu oyundan çıkarsa çalışmaz. |
| **Oyuncu objenin yakınındayken** | `player` | Her oyuncu için ayrı çalışır; ilki oyuncu yaklaştıktan {Seconds} saniye sonra. Mesafe objenin ortasından ölçülür. |
| **Oyuncu objeye bakınca** | `player` | Oyuncu her baktığında bir kez çalışır; yeniden çalışması için oyuncunun bir kez başka yere bakması gerekir. Arada duvar ya da başka katı şeyler varsa obje görünmez sayılır; gizlenmiş objeye bakılamaz. |
| **Oyuncu objeye dokununca** | `player` | Objeyi saran, objeyle aynı yöne dönük kutu oyuncunun bedeniyle karşılaştırılır; üstünde durmak ya da yaslanmak da sayılır. İçinden geçilebilen şeylerde de çalışır; örneğin görünmez bir kutu (Unity'de Visible ve Collidable kapalı) ya da gizlenmiş bir obje. |
| **Oyuncu objeye yaklaşınca** | `player` | Mesafe objenin ortasından ölçülür. İçeri giren her oyuncu için bir kez çalışır; proje başlarken zaten yakında olan ya da yeni dirilen oyuncu için de. SCP-079'un bedeni olmadığı için sayılmaz. |
| **Oyuncu objeyi kullanınca** | `player`, `item` | Oyuncu objede etkileşim tuşuna bastığında çalışır. Bunun için objeyi takip eden görünmez bir alan yapılır. Basılı tutma süresi varsa tuş basılı tutulmalı. İzin varsa oyuncunun, tıpkı kapılardaki gibi, bu izne sahip bir kartı (ya da rolü ya da bypass modu) olmalı. Gizli obje kullanılamaz. Bir objedeki birkaç olay en uzun basılı tutma süresini paylaşır. Çok büyük objeler sadece ortasına yakın yerden kullanılabilir. |

### Oyuncular

| Olay | Verdikleri | Ne yapar |
|---|---|---|
| **Oyuncu bir başarım kazandı** | `player`, `achievement` | Oyun bir oyuncuya bir başarım verdiği her seferde olur; oyuncu ona zaten sahip olsa bile. |
| **Oyuncu görünen adını değiştirdi** | `player`, `oldNickname`, `newNickname` | Bir oyuncunun görünen adı değiştikten hemen sonra olur. |
| **Oyuncu görünen adını değiştirirken** | `player`, `oldNickname`, `newNickname` | Bir oyuncunun başkalarına görünen adı değişirken olur. Yeni adı değiştirebilirsin. Olayı iptal edersen gerçekleşmez. |
| **Oyuncu hareket biçimini değiştirdi** | `player`, `oldState`, `newState` | Bir oyuncu çömelmeye, sessiz yürümeye, yürümeye ya da koşmaya başladığında veya bıraktığında olur. |
| **Oyuncu kelepçelendi** | `player`, `target` | Bir oyuncu kelepçelendikten hemen sonra olur. Hedef, kelepçelenen kişidir. |
| **Oyuncu kelepçelenirken** | `player`, `target` | Bir oyuncu başka birini kelepçelemeye çalıştığında olur. Oyuncu kelepçeleyendir; hedef kelepçelenen kişidir. Olayı iptal edersen gerçekleşmez. |
| **Oyuncu noclip'i açıp kapattı** | `player`, `isNoclipping` | Noclip açıldıktan ya da kapandıktan hemen sonra olur. |
| **Oyuncu noclip'i açıp kapatırken** | `player`, `newNoclipState` | Bir oyuncu, yetkisi olmasa bile noclip tuşuna bastığında olur. İptal edersen her şey olduğu gibi kalır; olaya izin verirsen uçabilir. |
| **Oyuncu sunucudan ayrıldı** | `player` | Bir oyuncu, hangi nedenle olursa olsun bağlantısını kestiğinde olur. Adı ve hesap kimliği hâlâ okunabilir ama eşyaları ve konumu çoktan silinmiş olabilir. |
| **Oyuncu sunucudan ayrılırken** | `player` | Oyuncu gitmeden hemen önce olur; eşyaları ve konumu hâlâ okunabilir. |
| **Oyuncu sunucuya katıldı** | `player` | Bir oyuncu bağlanıp oynamaya hazır olduğunda bir kez olur. Henüz rolü yoktur, bu yüzden burada eşya verme; rol değişimini bekle. |
| **Oyuncu zıpladı** | `player`, `jumpStrength` | Bir oyuncu her zıpladığında olur. 'jumpStrength', zıplamanın yukarı doğru hızıdır. |
| **Oyuncunun görünüp görünmediği denetlendi** | `player`, `target`, `isVisible` | Sunucu kimin kimi göreceğine karar verirken, her oyuncu çifti için saniyede birçok kez olur. 'isVisible' değerini değiştirerek bir oyuncuyu başka bir oyuncudan gizleyebilir ya da gösterebilirsin. *(gelişmiş)* |
| **Oyuncunun kelepçesi çıkarıldı** | `player`, `target`, `canUnDetainAsScp` | Kelepçeli bir oyuncu kurtarıldıktan hemen sonra olur. |
| **Oyuncunun kelepçesi çıkarılırken** | `player`, `target`, `canUnDetainAsScp` | Bir oyuncu kelepçeli birini kurtarmaya çalıştığında olur. Hedef, kurtarılan kişidir. SCP'ler kimseyi kurtaramaz. Olayı iptal edersen gerçekleşmez. |
| **Seyirci izlediği oyuncuyu değiştirdi** | `player`, `oldTarget`, `newTarget` | Ölü bir oyuncu başka birini izlemeye başladığında ya da kimseyi izlemeyi bıraktığında olur. |

### Envanter

| Olay | Verdikleri | Ne yapar |
|---|---|---|
| **Oyuncu elindeki eşyayı değiştirdi** | `player`, `oldItem`, `newItem` | Bir oyuncu başka bir eşya çıkardıktan ya da elini boşalttıktan hemen sonra olur. |
| **Oyuncu elindeki eşyayı değiştirirken** | `player`, `oldItem`, `newItem` | Bir oyuncu başka bir eşya çıkardığında ya da eldekini kaldırdığında olur. Eski eşya boşsa eli boştu; yeni eşya boşsa eli boş kalıyor. Olayı iptal edersen gerçekleşmez. |
| **Oyuncu eşyayı almaya başlarken** | `player`, `pickup` | Bir oyuncu yerden herhangi bir şey almaya başladığında olur; alma biraz sürer. İptal edersen başlayamaz. |
| **Oyuncu eşyayı almayı bitirdi** | `player`, `pickup` | Eşya, mermi, zırh ya da şeker torbası olsun, alma süresi dolduğunda, verilmeden hemen önce olur. |
| **Oyuncu eşyayı fırlattı** | `player`, `pickup`, `rigidbody` | Bir eşya dünyaya fırlatıldıktan hemen sonra olur. |
| **Oyuncu eşyayı fırlatırken** | `player`, `pickup`, `rigidbody` | Bırakılan bir eşya oyuncunun elinden kuvvetle çıktığında olur. İptal edersen eşya onda kalır. |
| **Oyuncu eşyayı yere bıraktı** | `player`, `pickup`, `throw` | Bir eşya oyuncunun envanterinden çıkıp yere düştükten hemen sonra olur. |
| **Oyuncu eşyayı yere bırakırken** | `player`, `item`, `throw` | Bir oyuncu envanterinden bir eşyayı bıraktığında ya da fırlattığında olur. İptal edersen eşya onda kalır; bırakma ile fırlatma arasında seçim yapabilirsin. |
| **Oyuncu mermi aldı** | `player`, `ammoType`, `ammoAmount`, `ammoPickup` | Bir oyuncu mermi aldıktan hemen sonra olur. |
| **Oyuncu mermi almaya başlarken** | `player`, `ammoPickup` | Bir oyuncu yerdeki bir mermi kutusunu almaya başladığında olur. Olayı iptal edersen gerçekleşmez. |
| **Oyuncu mermi almayı bitirdi (hiç olmaz)** | `player`, `ammoPickup` | Oyun bunu hiç bildirmez. Mermi için de olan 'Oyuncu eşyayı almayı bitirdi' olayını kullan. *(gelişmiş)* |
| **Oyuncu mermi alırken** | `player`, `ammoType`, `ammoAmount`, `ammoPickup` | Bir oyuncu bir mermi kutusu aldığında olur. Kaç mermi alacağını değiştirebilirsin. Olayı iptal edersen gerçekleşmez. |
| **Oyuncu mermi bıraktı** | `player`, `type`, `amount`, `ammoPickup` | Bir oyuncu mermiyi yere kutu olarak bıraktıktan hemen sonra olur. |
| **Oyuncu mermi bırakırken** | `player`, `type`, `amount` | Bir oyuncu yedek mermisinden bırakırken, kutu yerde belirmeden önce olur. İptal edersen mermi onda kalır. |
| **Oyuncu yerdeki eşyayı aldı** | `player`, `item` | Yerdeki bir eşya oyuncunun envanterine eklendikten hemen sonra olur. |
| **Oyuncu yerdeki eşyayı alırken** | `player`, `pickup` | Bir oyuncu yerdeki bir eşyayı almayı bitirdiğinde, eşya envanterine girmeden hemen önce olur. Mermi, zırh ve şeker torbasının kendi olayları vardır. İptal edersen eşya yerde kalır. |
| **Oyuncu zırh aldı** | `player`, `bodyArmorItem` | Bir oyuncu bir zırh aldıktan hemen sonra olur. |
| **Oyuncu zırh almaya başlarken** | `player`, `bodyArmorPickup` | Bir oyuncu yerdeki bir zırhı almaya başladığında olur. Olayı iptal edersen gerçekleşmez. |
| **Oyuncu zırh almayı bitirdi (hiç olmaz)** | `player`, `bodyArmorPickup` | Oyun bunu hiç bildirmez. Zırh için de olan 'Oyuncu eşyayı almayı bitirdi' olayını kullan. *(gelişmiş)* |
| **Oyuncu zırh alırken** | `player`, `bodyArmorPickup` | Bir oyuncu yerden bir zırh aldığında olur. Olayı iptal edersen gerçekleşmez. |
| **Oyuncu şeker torbası aldı** | `player`, `candyPickup`, `candyItem` | Bir oyuncu SCP-330 şeker torbasını aldıktan hemen sonra olur. |
| **Oyuncu şeker torbası alırken** | `player`, `candyPickup` | Bir oyuncu yerden SCP-330 şeker torbasını aldığında olur. Olayı iptal edersen gerçekleşmez. |

### Durum etkileri

| Olay | Verdikleri | Ne yapar |
|---|---|---|
| **Oyuncunun etkisi değişirken** | `player`, `effectName`, `effect`, `intensity`, `duration` | Bir etki açıldığında, kapandığında, güçlendiğinde ya da zayıfladığında olur. Yoğunluk 0 ise etki biter; yoğunluğu ve süreyi değiştirebilirsin. Olayı iptal edersen gerçekleşmez. |
| **Oyuncunun etkisi değişti** | `player`, `effectName`, `effect`, `intensity`, `duration` | Bir etki açıldıktan, kapandıktan ya da değiştikten hemen sonra olur. |

### Hasar ve patlamalar

| Olay | Verdikleri | Ne yapar |
|---|---|---|
| **Bir atış hasar vermek üzereyken** | `player`, `firearmItem`, `hitregModuleBase` | Bir silah bir şeye isabet edip hasar uygulanmak üzereyken olur. Olayı iptal edersen gerçekleşmez. |
| **Ceset oluştu** | `player`, `ragdoll`, `damage`, `damageType`, `weapon`, `isHeadshot` | Ölen bir oyuncunun cesedi yerde belirdikten hemen sonra olur. |
| **Ceset oluşurken** | `player`, `ragdollPrefab`, `damage`, `damageType`, `weapon`, `isHeadshot` | Ölen bir oyuncunun cesedi oluşturulmadan hemen önce olur. İptal edersen ceset kalmaz. |
| **El bombası patladı** | `timedGrenade`, `player`, `position` | Süreli bir el bombası patladıktan hemen sonra olur. |
| **El bombası patlamak üzereyken** | `timedGrenade`, `player`, `position` | Atılan bir el bombasının, SCP-018'in ya da SCP-2176'nın süresi dolduğunda olur; oyuncu onu atan kişidir. Patlamanın yerini değiştirebilirsin. İptal edersen hiç patlamaz. |
| **Kan lekesi oluştu** | `player`, `attacker`, `hitPosition`, `raycastStart` | Bir kan lekesi oluştuktan hemen sonra olur. *(gelişmiş)* |
| **Kan lekesi oluşurken** | `player`, `attacker`, `hitPosition`, `raycastStart` | Vurulan bir oyuncunun kanı duvara ya da zemine sıçrarken olur. Lekenin yerini değiştirebilirsin. İptal edersen kan oluşmaz. *(gelişmiş)* |
| **Kurşun izi oluştu** | `player`, `decalType`, `hitPosition`, `raycastStart` | Bir kurşun izi oluştuktan hemen sonra olur. *(gelişmiş)* |
| **Kurşun izi oluşurken** | `player`, `decalType`, `hitPosition`, `raycastStart` | Bir kurşun duvarda iz bıraktığında olur. İzin yerini değiştirebilirsin. İptal edersen iz kalmaz. *(gelişmiş)* |
| **Oyuncu boş silahın tetiğini çekerken** | `player`, `firearmItem` | Bir oyuncu silahta mermi yokken ateş etmeye çalıştığında olur. Olayı iptal edersen gerçekleşmez. |
| **Oyuncu boş silahın tetiğini çekti** | `player`, `firearmItem` | Boş bir silahın tetiği çekildikten hemen sonra olur. |
| **Oyuncu disruptor atış kipini değiştirdi** | `player`, `firearmItem`, `singleShotMode` | Bir oyuncu parçacık disruptor'ı tek atış ile seri atış arasında değiştirdiğinde olur. |
| **Oyuncu el bombası atarken** | `player`, `throwableItem`, `fullForce` | Bir oyuncu bir el bombası, top ya da kartopu attığında olur. İptal edersen elinde kalır. |
| **Oyuncu el bombası attı** | `player`, `throwableItem`, `projectile`, `fullForce` | Bir el bombası, top ya da kartopu atıldıktan hemen sonra olur. Mermi, uçan nesnenin kendisidir. |
| **Oyuncu hasar aldı** | `player`, `attacker`, `damage`, `damageType`, `weapon`, `isHeadshot` | Bir oyuncu hasar aldıktan hemen sonra olur, öldürmese bile. Kanama ya da zehirde saniyede birçok kez olabilir. |
| **Oyuncu hasar alırken** | `player`, `attacker`, `damage`, `damageType`, `weapon`, `isHeadshot` | Bir oyuncu mermi, düşme, ateş, etki ya da SCP saldırısı gibi herhangi bir hasardan can ya da kalkan kaybetmeden hemen önce olur. Hasar miktarını değiştirebilirsin; düşme ve etkilerde saldıran boştur. Olayı iptal edersen gerçekleşmez. |
| **Oyuncu revolverin tamburunu çevirdi** | `player`, `revolver` | Revolverin tamburu çevrildikten hemen sonra olur. |
| **Oyuncu revolverin tamburunu çevirirken** | `player`, `revolver` | Bir oyuncu eğlence olsun diye revolverin tamburunu çevirdiğinde olur. Olayı iptal edersen gerçekleşmez. |
| **Oyuncu silah eklentilerini değiştirdi** | `player`, `firearmItem`, `oldAttachments`, `newAttachments` | Bir silahın eklentileri değiştikten hemen sonra olur. |
| **Oyuncu silah eklentilerini değiştirirken** | `player`, `firearmItem`, `oldAttachments`, `newAttachments` | Bir oyuncu silah tezgâhında bir silahın nişangâhını, namlusunu, dipçiğini ya da şarjörünü değiştirdiğinde olur. Yeni kombinasyonu değiştirebilirsin. Olayı iptal edersen gerçekleşmez. |
| **Oyuncu silah fenerini açıp kapattı** | `player`, `firearmItem`, `newState` | Silahın fener eklentisi açıldıktan ya da kapandıktan hemen sonra olur. |
| **Oyuncu silah fenerini açıp kapatırken** | `player`, `firearmItem`, `newState` | Bir oyuncu silahın fener eklentisini açıp kapattığında olur. Olayı iptal edersen gerçekleşmez. |
| **Oyuncu silahla nişan aldı** | `player`, `aiming`, `firearmItem` | Bir oyuncu nişan almaya başladığında ya da bıraktığında olur. 'aiming' değeri hangisi olduğunu söyler. |
| **Oyuncu silahı ateşledi** | `player`, `firearmItem` | Bir atış yapıldıktan hemen sonra olur. Her mermi için çalışır, bu yüzden saniyede birçok kez olabilir. |
| **Oyuncu silahı ateşlerken** | `player`, `firearmItem` | Bir oyuncu dolu bir silahın tetiğini her çektiğinde olur. İptal edersen atış gerçekleşmez. |
| **Oyuncu silahı boşalttı** | `player`, `firearmItem` | Boşaltma bittiğinde olur; silah kaldırıldığı için yarıda kalsa bile. |
| **Oyuncu silahı boşaltırken** | `player`, `firearmItem` | Bir oyuncu mermileri çıkarmak için doldurma tuşunu basılı tuttuğunda olur. İptal edersen mermiler silahta kalır. |
| **Oyuncu silahı doldurdu** | `player`, `firearmItem` | Bir doldurma bittiğinde olur; silah kaldırıldığı için yarıda kalsa bile. |
| **Oyuncu silahı doldururken** | `player`, `firearmItem` | Bir oyuncu doldurma tuşuna bastığında, silah şu an doldurulamasa bile olur. İptal edersen şarjör olduğu gibi kalır. |
| **Oyuncu öldü** | `player`, `attacker`, `damage`, `damageType`, `weapon`, `isHeadshot`, `oldRole`, `oldPosition`, `oldVelocity`, `oldCameraRotation` | Bir oyuncu öldükten hemen sonra olur. Kimse neden olmadıysa saldıran boştur. Eski rol, konum ve hız, oyuncunun ölmeden önceki değerleridir. |
| **Oyuncu ölürken** | `player`, `attacker`, `damage`, `damageType`, `weapon`, `isHeadshot` | Bir oyuncunun canı sıfıra indiğinde, ölmeden hemen önce olur. İptal edersen canı sıfırın altında olarak hayatta kalır; canını bir sayıya ayarla, yalnızca iyileştirmek yetmez. |
| **Oyuncunun favori eklentileri kaydedildi** | `player`, `firearmType`, `oldAttachments`, `newAttachments` | Bir oyuncunun favori eklentileri kaydedildikten hemen sonra olur. *(gelişmiş)* |
| **Oyuncunun favori eklentileri kaydedilirken** | `player`, `firearmType`, `oldAttachments`, `newAttachments` | Bir oyuncunun oyunu, bir silah türü için sevdiği eklentileri sunucuya bildirdiğinde olur. Olayı iptal edersen gerçekleşmez. *(gelişmiş)* |
| **Patlama oldu** | `player`, `position`, `settings`, `explosionType`, `destroyDoors` | Bir patlama olduktan hemen sonra olur. |
| **Patlama olurken** | `player`, `position`, `settings`, `explosionType`, `destroyDoors` | Herhangi bir şey patladığında olur: el bombaları, SCP-018, pembe şeker, SCP-207, Jailbird, parçacık disruptor ya da bir script. Yerini ve türünü değiştirebilir, kapıları kırıp kırmayacağına karar verebilirsin. Olayı iptal edersen gerçekleşmez. |
| **Sunucu vuruş işaretine izin verip vermeyeceğine karar verdi** | `player`, `victim`, `damage`, `damageType`, `weapon`, `isHeadshot`, `result` | Bir vuruştan sonra oyun, atıcının vuruş işareti görüp göremeyeceğini denetlediğinde olur; örneğin görünmez oyuncular için işaret verilmez. 'result', gösterilip gösterilmeyeceğini söyler. *(gelişmiş)* |
| **Vuruş işareti gösterildi** | `player`, `size`, `playedAudio`, `hitmarker` | Vuruş işareti atıcıya gösterildikten hemen sonra olur. |
| **Vuruş işareti gösterilirken** | `player`, `size`, `playAudio`, `hitmarker` | Bir atıştan sonra nişangâhtaki çarpı işareti yanıp sönmeden hemen önce olur. Boyutunu ya da sesini değiştirebilirsin. İptal edersen işaret görünmez. |

### Ses

| Olay | Verdikleri | Ne yapar |
|---|---|---|
| **Anons sistemi bir SCP'nin ölümünü duyurdu** | `player`, `announcement`, `damage`, `damageType`, `weapon`, `isHeadshot` | CASSIE bir SCP'nin sonlandırıldığını duyurduktan hemen sonra olur. |
| **Anons sistemi bir SCP'nin ölümünü duyurmak üzereyken** | `player`, `announcement`, `damage`, `damageType`, `weapon`, `isHeadshot` | Bir SCP öldüğünde ve CASSIE bunun sonlandırıldığını duyurmak üzereyken olur. Metni değiştirebilir ya da susturabilirsin. Olayı iptal edersen gerçekleşmez. |
| **Bir CASSIE anonsu başladı** |  | Bir anons duyulmaya başlayınca olur. |
| **Bir CASSIE anonsu bitti** |  | Bir anons sonuna kadar duyulunca olur. |
| **Bir CASSIE anonsu durduruldu** |  | Bir anons sıradan çıkarıldıktan ya da kesildikten sonra olur. |
| **Bir CASSIE anonsu durdurulmak üzereyken** |  | Bir anons sıradan çıkarılmadan ya da kesilmeden önce olur. Olayı iptal edersen gerçekleşmez. |
| **Bir CASSIE anonsu sıraya girdi** |  | Bir CASSIE anonsu sıraya girdikten sonra olur. |
| **Bir CASSIE anonsu sıraya girmek üzereyken** |  | Her CASSIE anonsu sıraya girmeden önce olur. Olayı iptal edersen gerçekleşmez. |
| **Bir CASSIE anonsu çalmak üzereyken** |  | Sıradaki anons duyulmaya başlamadan önce olur. Olayı iptal edersen gerçekleşmez. |
| **CASSIE sırası temizlendi** |  | Bekleyen bütün anonslar birden silinince olur. |
| **Oyuncu başka bir oyuncuyu duyarken** | `player`, `sender` | Bir oyuncu başka bir oyuncudan gelen her ses paketini almadan hemen önce olur. İptal edersen dinleyen kişi göndereni duymaz. *(gelişmiş)* |
| **Oyuncu interkom konuşmasını bitirdi** | `player`, `state` | Bir interkom konuşması bittiğinde ve interkom yeniden dolmaya başladığında olur. |
| **Oyuncu interkomda konuşurken** | `player`, `state` | Bir oyuncu tesis interkomunda konuşurken saniyede birçok kez olur. İptal edersen interkomdan duyulmaz. |
| **Oyuncu konuşurken** | `player` | Bir oyuncu her ses paketi gönderdiğinde olur. İptal edersen o paket kimse tarafından duyulmaz. *(gelişmiş)* |

### Eşyalar

| Olay | Verdikleri | Ne yapar |
|---|---|---|
| **Eşya SCP-914'ten geçince** | `player`, `item`, `setting` | SCP-914 bir eşyayı işledikten sonra çalışır; giren ya da çıkan bu eşya olabilir. 'item' çıkan eşyadır, hiçbir şey çıkmadıysa boştur. Yerdeki eşyalarda 'player' boştur. Eşya boşsa bu scriptin yanındaki eşya, o da yoksa her eşya demektir. |
| **Eşya alınınca** | `player`, `item` | Oyuncu eşyayı yerden alınca çalışır. Bloklarla verilen eşyalar sayılmaz. Eşya boşsa bu scriptin yanındaki eşya, o da yoksa her eşya demektir. |
| **Eşya birine zarar vermeden önce** | `player`, `item`, `target`, `damage` | Silah ya da bomba bir oyuncuya zarar vermeden önce çalışır. 'damage' değiştirilebilir ya da olay iptal edilebilir. Bombalarda 'item' boştur. Eşya boşsa bu scriptin yanındaki eşya, o da yoksa her eşya demektir. |
| **Eşya elden çıkınca** | `player`, `item` | Oyuncu eşyayı artık elinde tutmayınca çalışır: başka eşya alınca, bırakınca, tüketince ya da kaybedince. Eşya boşsa bu scriptin yanındaki eşya, o da yoksa her eşya demektir. |
| **Eşya ele alınınca** | `player`, `item` | Oyuncu eşyayı eline alınca çalışır. Eşya boşsa bu scriptin yanındaki eşya, o da yoksa her eşya demektir. |
| **Eşya fırlatılınca** | `player`, `item` | El bombası ya da fırlatılan başka bir eşya elden çıkınca çalışır. 'item' uçan eşyadır. Eşya boşsa bu scriptin yanındaki eşya, o da yoksa her eşya demektir. |
| **Eşya kullanılmadan önce** | `player`, `item` | Oyuncu eşyayı kullanmaya başlayınca çalışır. Olayı iptal edersen kullanım durur. Diğer eşyalarda kendi hareketi sayılır: jeton atılması, kart incelenmesi, fener ya da telsizin açılıp kapanması, yakın dövüş silahının savrulması, bombanın atılmak üzere olması. Eşya boşsa bu scriptin yanındaki eşya, o da yoksa her eşya demektir. |
| **Eşya kullanılınca** | `player`, `item` | Eşya kullanıldıktan sonra çalışır: jeton atılınca, kart incelenince, fener ya da telsiz açılıp kapanınca, yakın dövüş silahı savrulunca ve normal kullanımı kapalı eşyada da. Silahlarda bunun yerine 'Silah ateş edince', fırlatılan eşyalarda 'Eşya fırlatılınca' çalışır. Eşya boşsa bu scriptin yanındaki eşya, o da yoksa her eşya demektir. |
| **Eşya patlayınca** | `player`, `item`, `position` | Fırlatılan bomba patlayınca çalışır. 'player' bombayı atan oyuncudur. Eşya boşsa bu scriptin yanındaki eşya, o da yoksa her eşya demektir. |
| **Eşya reddedilince** | `player`, `item` | Oyuncunun rolü eşyayı alamıyorsa ve almaya çalışırsa çalışır. 'item' yerdeki eşyadır. Eşya boşsa bu scriptin yanındaki eşya, o da yoksa her eşya demektir. |
| **Eşya yere bırakılınca** | `player`, `item` | Oyuncu eşyayı bırakınca ya da atınca, ölünce ya da kelepçelenince eşya yere düştüğünde de çalışır. 'item' yerdeki eşyadır. Eşya boşsa bu scriptin yanındaki eşya, o da yoksa her eşya demektir. |
| **Eşyanın etkileri uygulanırken** | `player`, `usableItem`, `continueProcess` | Bir eşyanın kullanma süresi dolduğunda, iyileştirme ve etkileri verilmeden hemen önce olur. İptal edersen hiçbir şey verilmez ve eşya onda kalır. *(gelişmiş)* |
| **Haritadaki bir eşya yerleştirildi** | `pickup` | Haritadaki bir eşya yerleştirildikten hemen sonra olur. Yerdeki eşyaya ulaşırsın. |
| **Haritadaki bir eşya yerleştirilirken** | `itemType` | Oyun raunt hazırlarken odalara eşya dağıtırken her eşya için olur; örneğin masadaki bir kart. Dolapların içindekiler sayılmaz. İptal edersen eşya konmaz. Türü değiştirmek bir işe yaramaz. |
| **Jailbird bir eyleme tepki verdi** | `player`, `jailbirdItem`, `message` | Jailbird böyle bir komutu işledikten hemen sonra olur. *(gelişmiş)* |
| **Jailbird bir eyleme tepki verirken** | `player`, `jailbirdItem`, `message`, `allowAttack`, `allowInspect` | Jailbird savurma, hamle yapma ya da inceleme gibi bir komut aldığında olur. 'allowAttack' ile saldırıyı yasaklayabilirsin; 'allowInspect' kapatılırsa yaptığı her şey engellenir. Olayı iptal edersen gerçekleşmez. *(gelişmiş)* |
| **Oyuncu SCP-1344 ile duvarın ardından görüldü** | `player`, `target` | SCP-1344 takan bir oyuncu başka bir oyuncuyu duvarların ardından görmeye başladığında olur. Oyuncu takan kişidir; hedef görülen kişidir. |
| **Oyuncu el fenerini açıp kapattı** | `player`, `lightItem`, `newState` | Bir el feneri ya da fener açıldıktan veya kapandıktan hemen sonra olur. |
| **Oyuncu el fenerini açıp kapatırken** | `player`, `lightItem`, `newState` | Bir oyuncu el fenerini ya da feneri açıp kapattığında olur. Olayı iptal edersen gerçekleşmez. |
| **Oyuncu eşyayı inceledi** | `player`, `item` | Bir oyuncu elindeki eşyayı incelemeye başladıktan hemen sonra olur. |
| **Oyuncu eşyayı incelerken** | `player`, `item` | Bir oyuncu elindeki eşyaya bakmak için inceleme tuşuna bastığında olur. Olayı iptal edersen gerçekleşmez. |
| **Oyuncu eşyayı kullandı** | `player`, `usableItem` | Kullanma süresi dolup eşya etkisini gösterdiğinde olur. |
| **Oyuncu eşyayı kullanmaktan vazgeçerken** | `player`, `usableItem` | Bir oyuncu bir eşyanın kullanımını bitmeden yarıda kestiğinde olur. İptal edersen kullanımı bitirmek zorunda kalır. |
| **Oyuncu eşyayı kullanmaktan vazgeçti** | `player`, `usableItem` | Bir oyuncu bir eşyanın kullanımını yarıda kestikten hemen sonra olur. |
| **Oyuncu eşyayı kullanırken** | `player`, `usableItem` | Bir oyuncu ilk yardım çantası, ağrı kesici, bir SCP eşyası gibi kullanma süresi olan bir şeyi kullanmaya başladığında olur. İptal edersen başlayamaz. |
| **Oyuncu kartı inceledi** | `player`, `keycardItem` | Bir oyuncu bir kartı incelemeye başladıktan hemen sonra olur. |
| **Oyuncu kartı incelerken** | `player`, `keycardItem` | Bir oyuncu elinde kart varken inceleme tuşuna bastığında olur. Olayı iptal edersen gerçekleşmez. |
| **Oyuncu telsiz menzilini değiştirdi** | `player`, `radioItem`, `range` | Bir telsizin menzili değiştikten hemen sonra olur. |
| **Oyuncu telsiz menzilini değiştirirken** | `player`, `radioItem`, `range` | Bir oyuncu telsizin menzil düğmesini çevirdiğinde olur. Başka bir menzil seçebilirsin. Olayı iptal edersen gerçekleşmez. |
| **Oyuncu telsizi açıp kapattı** | `player`, `radioItem`, `newState` | Bir telsiz açıldıktan ya da kapandıktan hemen sonra olur. |
| **Oyuncu telsizi açıp kapatırken** | `player`, `radioItem`, `newState` | Bir oyuncu telsizi açıp kapattığında olur. Olayı iptal edersen gerçekleşmez. |
| **Oyuncu yazı tura atarken** | `player`, `coinItem`, `isTails` | Bir oyuncu madeni para attığında olur. Sonucu 'isTails' ile belirleyebilirsin: yazı ya da tura. Olayı iptal edersen gerçekleşmez. |
| **Oyuncu yazı tura attı** | `player`, `coinItem`, `isTails` | Madeni para atıldıktan hemen sonra olur. 'isTails', yazı gelip gelmediğini söyler. |
| **Oyuncu şeker aldı** | `player`, `uses`, `playSound`, `allowPunishment`, `candyType` | Bir oyuncu SCP-330'un kasesinden şeker aldıktan hemen sonra olur. |
| **Oyuncu şeker alırken** | `player`, `uses`, `playSound`, `allowPunishment`, `candyType` | Bir oyuncu SCP-330'un şeker kasesine elini uzattığında olur. İkiden fazla şeker almak ellerini keser; sayıyı, sesi, cezayı ve şekerin rengini değiştirebilirsin. Olayı iptal edersen gerçekleşmez. |
| **SCP-1509 bir eyleme tepki verdi** | `player`, `scp1509Item`, `message` | SCP-1509 böyle bir komutu işledikten hemen sonra olur. *(gelişmiş)* |
| **SCP-1509 bir eyleme tepki verirken** | `player`, `scp1509Item`, `message`, `allowAttack`, `allowInspect` | SCP-1509 sallama ya da inceleme gibi bir komut aldığında olur. Saldırıyı ya da incelemeyi yasaklayabilirsin. Olayı iptal edersen gerçekleşmez. *(gelişmiş)* |
| **Silah ateş edince** | `player`, `item`, `target`, `position`, `hit` | Her atıştan sonra bir kez çalışır; pompalı birçok saçma atsa da. Oyuncu vurulmadıysa 'target' boştur. Eşya boşsa bu scriptin yanındaki eşya, o da yoksa her eşya demektir. |
| **Silah ateş etmeden önce** | `player`, `item` | Her atıştan önce çalışır. Olayı iptal edersen ateş edilmez. Eşya boşsa bu scriptin yanındaki eşya, o da yoksa her eşya demektir. |
| **Silah şarjör değiştirmeden önce** | `player`, `item` | Oyuncu şarjör değiştirmeye başlayınca çalışır. Olayı iptal edersen silah doldurulmaz. Eşya boşsa bu scriptin yanındaki eşya, o da yoksa her eşya demektir. |
| **Telsiz pili azaldı** | `player`, `radioItem`, `drain` | Bir telsizin pili biraz azaldıktan hemen sonra, saniyede birçok kez olur. *(gelişmiş)* |
| **Telsiz pili azalırken** | `player`, `radioItem`, `drain` | Bir telsiz açıkken, pili azalırken saniyede birçok kez olur (konuşurken daha hızlı azalır). İptal edersen pil harcanmaz; 'drain' değerini de değiştirebilirsin. *(gelişmiş)* |
| **Yerde bir eşya belirdi** | `pickup` | Bir eşya herhangi bir nedenle yere düştüğünde olur: bırakılma, fırlatılma, doğma ya da bir script tarafından yapılma. |
| **Yerdeki bir eşya yok oldu** | `pickup` | Yerdeki bir eşya herhangi bir nedenle kaldırıldığında olur: alınma, harcanma, oyun ya da script tarafından yok edilme. |

### Roller

| Olay | Verdikleri | Ne yapar |
|---|---|---|
| **Oyuncu başlangıç eşyalarını aldı** | `player`, `items`, `inventoryReset` | Bir rol başlangıç eşyalarını ve mermisini verdikten hemen sonra olur. |
| **Oyuncu başlangıç eşyalarını alırken** | `player`, `items`, `inventoryReset` | Yeni bir rol başlangıç eşyalarını ve mermisini verirken olur. İptal edersen hiçbir şey verilmez. |
| **Oyuncu haritada doğarken** | `player`, `role`, `useSpawnPoint`, `spawnLocation`, `horizontalRotation` | Canlı rolü olan bir oyuncu haritaya yerleştirilmeden hemen önce olur. Doğuş konumunu ve yönünü değiştirebilir ya da doğuş noktasını atlayabilirsin. İptal edersen oraya taşınmaz. |
| **Oyuncu haritada doğdu** | `player`, `role`, `useSpawnPoint`, `spawnLocation`, `horizontalRotation` | Bir oyuncu haritaya yerleştirildikten hemen sonra olur. Onu istediğin yere ışınlamak için kullan. |
| **Oyuncu kaçarken** | `player`, `oldRole`, `newRole`, `escapeScenario` | Bir oyuncu kaçış bölgesine ulaştığında olur. Yeni rolü ya da kaçış türünü değiştirebilirsin. İptal edersen tesiste kalır. |
| **Oyuncu kaçtı** | `player`, `oldRole`, `newRole`, `escapeScenarioType` | Bir oyuncu kaçıp yeni rolünü aldıktan hemen sonra olur. |
| **Oyuncunun rolü değişirken** | `player`, `oldRole`, `newRole`, `changeReason`, `spawnFlags` | Bir oyuncuya yeni rol verildiğinde olur: raunt başlangıcı, takviye, ölüm, kaçış, scriptler. Yeni rolü, sebebi ve doğuş ayarlarını değiştirebilirsin. Olayı iptal edersen gerçekleşmez. |
| **Oyuncunun rolü değişti** | `player`, `oldRole`, `newRole`, `changeReason`, `spawnFlags` | Bir oyuncu yeni rol aldıktan hemen sonra olur. Seyirciler ve ölü oyuncuların da bir rolü vardır. |
| **SCP-1509 bir oyuncuyu geri getirdi** | `player`, `item`, `killedPlayer`, `revivedPlayer`, `respawnRole` | SCP-1509 ölü bir müttefiki geri getirdikten hemen sonra olur. |
| **SCP-1509 bir oyuncuyu geri getirirken** | `player`, `item`, `killedPlayer`, `revivedPlayer`, `respawnRole` | Bir oyuncu SCP-1509 ile bir insanı öldürdüğünde ve ölü bir müttefik geri gelmek üzereyken olur. Kimin hangi rolle döneceğini seçebilirsin. Olayı iptal edersen gerçekleşmez. |
| **Özel rol başlayınca** | `player`, `customRole` | Oyuncu rolü eşyaları, etkileri ve doğduğu yerle aldıktan sonra çalışır. |
| **Özel rol birine vurunca** | `player`, `customRole`, `target`, `damage` | Hasar vurmadan önce çalışır. 'player' vuran, 'target' vurulan kişidir. |
| **Özel rol bitince** | `player`, `customRole`, `reason` | Her sebepte çalışır: ölüm, başka rol, sunucudan çıkma ya da rolün alınması. |
| **Özel rol hasar alınca** | `player`, `customRole`, `attacker`, `damage` | Hasar vurmadan önce çalışır. Hasarı değiştir ya da olayı iptal ederek hasarı engelle. |
| **Özel rol ölünce** | `player`, `customRole`, `attacker` | Oyuncu role sahipken ölünce çalışır. Ardından rol biter. |

### NPC'ler

| Olay | Verdikleri | Ne yapar |
|---|---|---|
| **Biri NPC ile konuşunca** | `npc`, `player` | Oyuncu NPC'ye bakıp E'ye basınca çalışır. Konuşma mesafesi 0'dan büyük olmalı. |
| **NPC hasar alınca** | `npc`, `player`, `damage` | Hasar vurmadan önce çalışır. Hasarı değiştir ya da olayı iptal ederek hasarı engelle. Ölümsüz NPC'lerde çalışmaz. |
| **NPC takılınca** | `npc`, `point` | Duvar, kapalı kapı ya da yükseklik farkı NPC'yi birkaç saniye durdurunca çalışır. NPC o hedeften vazgeçer; oyuncu takip eden NPC oyuncu yer değiştirene kadar bekler. |
| **NPC varınca** | `npc`, `point` | NPC hedefine ya da bir devriye noktasına yürüyüp varınca çalışır. |
| **NPC ölünce** | `npc`, `player` | NPC ölünce bir kez çalışır. NPC biraz sonra kaldırılır ve yeniden doğma süresi dolunca geri gelir. |

### Komutlar

| Olay | Verdikleri | Ne yapar |
|---|---|---|
| **Bir komut çalıştırıldı** | `player`, `commandType`, `commandName`, `argumentText`, `arguments`, `executedSuccessfully`, `response` | Bir komut çalıştıktan hemen sonra olur. Sunucu konsolu ve yönetim paneli komutlarının yanıtını değiştirebilirsin; oyuncu konsolu komutları çoktan yanıtlanmıştır. |
| **Bir komut çalıştırılırken** | `player`, `commandType`, `commandFound`, `commandName`, `argumentText`, `arguments` | Biri sunucu konsoluna, yönetim paneline ya da kendi oyuncu konsoluna bir komut yazdığında, komut bulunsa da bulunmasa da olur. İptal edersen komut çalışmaz. |
| **Komut kullanılınca** | `player`, `arguments` | Yazılanlar kontrol edildikten sonra çalışır. Komutun her girdisi kendi adıyla bir değerdir. Komutu boş bırakırsan bu projenin bütün komutlarını dinler. |

### Ayar menüsü ve tuşlar

| Olay | Verdikleri | Ne yapar |
|---|---|---|
| **Menü ayarı değişince** | `player`, `entry`, `number`, `text`, `isOn` | Oyuncu bir anahtarı, kaydırıcıyı, listeyi ya da yazıyı değiştirince çalışır. Oyuncunun girerken zaten sahip olduğu değer sayılmaz. Öğeyi boş bırakırsan bütün menüyü dinler. |
| **Menü butonuna basılınca** | `player`, `entry` | Butonlar oyunun ayar menüsündedir (Sunucuya özel ayarlar). Butonu boş bırakırsan menünün bütün butonlarını dinler. |
| **Tuş bırakılınca** | `player`, `entry` | Oyuncu tuşu bırakınca çalışır. Tuşu boş bırakırsan menünün bütün tuşlarını dinler. |
| **Tuşa basılınca** | `player`, `entry` | Oyuncular gerçek tuşu oyunun ayar menüsünden seçer. Tuşu boş bırakırsan menünün bütün tuşlarını dinler. |

### Bölgeler

| Olay | Verdikleri | Ne yapar |
|---|---|---|
| **Oyuncu bölgeden çıkınca** | `player`, `zone` | Yaşayan bir oyuncu bölgeden çıkınca, bölgenin içinde ölünce ya da oyuncu içindeyken bölge kapatılınca çalışır. Oyuncu oyundan çıkınca ya da proje bitince çalışmaz, çünkü o zaman kimse karşılık veremez. Bir ziyaret için asla iki kez çalışmaz. |
| **Oyuncu bölgenin içindeyken** | `player`, `zone` | Her oyuncu için ayrı çalışır; ilki oyuncu girdikten {Seconds} saniye sonra. Hasar, iyileştirme ya da sayaç için uygun. |
| **Oyuncu bölgeye girince** | `player`, `zone` | Bölgeler Unity'de çizilir. Bu projenin bütün bölgelerini dinlemek için bölgeyi boş bırak, ya da scripti bir bölgenin yanına koy. Proje başlarken içeride olan oyuncu girmiş sayılır. Oyuncu bölgenin içinde yeniden dirilirse tekrar çalışır. |

### Kapılar ve asansörler

| Olay | Verdikleri | Ne yapar |
|---|---|---|
| **Asansör bir sonraki adıma geçti** | `elevator`, `oldSequence`, `newSequence` | Bir asansör adımlarında ilerlerken olur: başlama, kapı kapanma, hareket, varış, kapı açılma, hazır. |
| **Fırlatılan bir kart kapıyı açmak üzereyken** | `door`, `keycard`, `canOpen` | Fırlatılan bir kart kapıya ulaşınca olur. Açıp açamayacağına karar verebilirsin. Olayı iptal edersen gerçekleşmez. |
| **Fırlatılan bir kart kapıyı kullandı** | `door`, `keycard` | Fırlatılan bir kart bir kapıyı kullandıktan sonra olur. |
| **Kapı onarıldı** | `door`, `remainingHealth` | Kırık bir kapı onarıldıktan hemen sonra olur. |
| **Kapı onarılırken** | `door`, `remainingHealth` | Kırık bir kapı onarılmak üzereyken olur. Geri kazanacağı canı değiştirebilirsin. Olayı iptal edersen gerçekleşmez. |
| **Kapının kilidi değişti** | `door`, `prevLockReason`, `lockReason` | Bir kapıyı kilitleyen sebepler değiştiğinde olur: SCP-079, kilitlenme, warhead, bir yetkili, bir script. Hem eski hem yeni sebepler verilir. |
| **Kontrol noktası kapısı bir sonraki adıma geçerken** | `checkpointDoor`, `currentSequence`, `newSequence` | Bölgeler arasındaki bir kontrol noktası kapısı adımlarında ilerlerken olur: bekliyor, izin verildi, açık, kapanmak üzere. Sonraki adımı değiştirebilirsin. Olayı iptal edersen gerçekleşmez. |
| **Kontrol noktası kapısı bir sonraki adıma geçti** | `checkpointDoor`, `currentSequence` | Bir kontrol noktası kapısı bir sonraki adıma geçtikten hemen sonra olur. |
| **Oyuncu asansörü çağırdı** | `player`, `elevator`, `panel` | Bir oyuncu bir asansörü yola çıkardıktan hemen sonra olur. |
| **Oyuncu asansörü çağırırken** | `player`, `elevator`, `panel` | Bir oyuncu asansörün içinden ya da dışından düğmesine bastığında, asansör meşgul ya da kilitli olsa bile olur (o zaman iptal edilmiş olarak başlar). İptal edersen asansör kalır; olaya izin verirsen yine de gider. |
| **Oyuncu bir kapıya hasar verdi** | `player`, `door`, `damage`, `damageType` | Kırılabilir bir kapı hasar aldıktan sonra olur. |
| **Oyuncu bir kapıya hasar vermek üzereyken** | `player`, `door`, `damage`, `damageType` | Kırılabilir bir kapı hasar almak üzereyken olur. Kimse sebep olmadıysa oyuncu boştur. Hasarı ya da türünü değiştirebilirsin. Olayı iptal edersen gerçekleşmez. |
| **Oyuncu kapıyı kullandı** | `player`, `door`, `canOpen` | Bir oyuncu kapıyı kullandıktan hemen sonra olur. Kapının açılıp açılamadığını söyler. |
| **Oyuncu kapıyı kullanırken** | `player`, `door`, `canOpen` | Bir oyuncu kapı düğmesine bastığında, kapı açılmayacak olsa bile olur. Kapıyı açılmaya ya da kapalı kalmaya zorlayabilirsin. Olayı iptal edersen gerçekleşmez. |

### Odalar ve ışıklar

| Olay | Verdikleri | Ne yapar |
|---|---|---|
| **Odanın ışık rengi değişti** | `room`, `newState` | Bir odanın ışık rengi, örneğin alarm için değiştirildiğinde olur. |
| **Odanın ışıkları açıldı ya da kapandı** | `room`, `newState` | Bir odanın ışıkları, örneğin SCP-079, onu yok eden aşırı yükleme ya da bir script yüzünden açıldığında ya da kapandığında olur. |
| **Oyuncu başka bir bölgeye geçti** | `player`, `oldZone`, `newZone` | Bir oyuncu tesisin bir bölgesinden diğerine geçtiğinde olur; örneğin Hafif Muhafaza'dan Ağır Muhafaza'ya. |
| **Oyuncu başka bir odaya geçti** | `player`, `oldRoom`, `newRoom` | Bir oyuncu bir odadan başka bir odaya geçtiğinde olur. Odalardan biri boş olabilir; örneğin cep boyutunda ya da dışarıdayken. |

### Harita ve schematic'ler

| Olay | Verdikleri | Ne yapar |
|---|---|---|
| **Başlayınca** |  | Schematic içinde: doğduktan hemen sonra. Pakette: her rauntun başında. |
| **Bir eşya asansörden çıktı** | `pickup`, `elevator` | Yerdeki bir eşya artık asansör kabininde olmayınca olur. |
| **Bir eşya asansöre girdi** | `pickup`, `elevator` | Yerdeki bir eşya asansör kabininin içine girince olur. |
| **Bir eşya bir waypoint alanına girdi** | `pickup`, `waypoint` | Yerdeki bir eşya bir waypoint objesinin alanına girince olur. |
| **Bir eşya bir waypoint alanından çıktı** | `pickup`, `waypoint` | Yerdeki bir eşya bir waypoint objesinin alanından çıkınca olur. |
| **Bir oyuncu asansörden indi** | `player`, `elevator` | Bir oyuncu asansör kabininden çıkınca olur. |
| **Bir oyuncu asansöre bindi** | `player`, `elevator` | Bir oyuncu asansör kabinine girince olur. |
| **Bir oyuncu bir waypoint alanına girdi** | `player`, `waypoint` | Bir oyuncu bir waypoint objesinin alanına girince olur. |
| **Bir oyuncu bir waypoint alanından çıktı** | `player`, `waypoint` | Bir oyuncu bir waypoint objesinin alanından çıkınca olur. |
| **Harita oluşturuldu** | `seed` | Tesis oluşturulduktan hemen sonra olur. Odalar ve kapılar artık vardır. |
| **Harita oluşturulurken** | `seed` | Yeni raundun tesisi oluşturulurken, henüz kimse oynamadan olur; bildiğin bir yerleşim için 'seed' değerini ayarla. İptal edersen hiç tesis oluşmaz, bunu asla yapma. Yalnızca paket scriptleri bunu alır. |
| **Harita ışınlayıcısı bir oyuncuyu taşımak üzereyken** | `player`, `teleport`, `target`, `position` | Oyuncu, hazır olan bir MapEditorReborn ışınlayıcısına girdiğinde, taşınmadan önce çalışır. Engelleyebilirsin. |
| **Harita ışınlayıcısı bir oyuncuyu taşıyınca** | `player`, `teleport`, `target`, `position` | Bir MapEditorReborn ışınlayıcısı oyuncuyu taşıdıktan sonra çalışır. |
| **Jeneratörün şarjı bitmek üzereyken** | `generator` | Bir jeneratörün şarjı tamamlandığında ve kalıcı olarak açılmak üzereyken olur. İptal edersen bekler; izin verene kadar her an tekrar sorar. |
| **Jeneratörün şarjı bitti** | `generator` | Bir jeneratör şarj olup açıldıktan hemen sonra olur. Hepsi açılınca SCP-079, odasındaki düğmeyle yeniden hapsedilebilir. |
| **Oyuncu atış hedefini vurdu** | `player`, `shootingTarget`, `damage`, `damageType`, `weapon`, `isHeadshot` | Bir oyuncu atış poligonundaki bir hedefi vurduktan hemen sonra olur. |
| **Oyuncu atış hedefini vururken** | `player`, `shootingTarget`, `damage`, `damageType`, `weapon`, `isHeadshot` | Bir oyuncu atış poligonundaki bir hedefe ateş ettiğinde olur. İptal edersen vuruş sayılmaz. |
| **Oyuncu bir tehlikeden çıkarken** | `player`, `hazard` | Bir oyuncu bir tehlikeden çıktığında olur. İptal edersen tehlike onu hâlâ içeride sayar. |
| **Oyuncu bir tehlikeden çıktı** | `player`, `hazard` | Bir oyuncu zararlı bir alandan çıktıktan hemen sonra olur. |
| **Oyuncu bir tehlikenin içine girdi** | `player`, `hazard` | Bir oyuncu zararlı bir alana girdikten hemen sonra olur. |
| **Oyuncu bir tehlikenin içine girerken** | `player`, `hazard` | Bir oyuncu bir tehlikeye, yani SCP-173'ün öfke izine, unutturucu bir buluta ya da bir çukura girdiğinde olur. İptal edersen tehlike onu yok sayar; içinde durduğu sürece tekrar sorar. |
| **Oyuncu camı hasarlandırdı** | `player`, `window`, `damage`, `damageType`, `weapon`, `isHeadshot` | Bir cam bir oyuncudan hasar aldıktan hemen sonra olur. |
| **Oyuncu camı hasarlandırırken** | `player`, `window`, `damage`, `damageType`, `weapon`, `isHeadshot` | Bir oyuncu kırılabilir bir cama ateş ettiğinde ya da vurduğunda olur. İptal edersen cam hasar almaz. |
| **Oyuncu cep boyutuna girdi** | `player` | Bir oyuncu cep boyutuna gönderildikten hemen sonra olur. |
| **Oyuncu cep boyutuna girerken** | `player` | SCP-106 ya da PocketCorroding etkisi bir oyuncuyu cep boyutuna göndermek üzereyken olur. İptal edersen oyuncu olduğu yerde kalır. |
| **Oyuncu cep boyutundan çıkarken** | `player`, `teleport`, `isSuccessful` | Bir oyuncu cep boyutunun bir çıkışına ulaştığında olur. 'isSuccessful' değeri canlı kurtulup kurtulmayacağını söyler; değiştirebilirsin. Olayı iptal edersen gerçekleşmez. |
| **Oyuncu cep boyutundan çıktı** | `player`, `teleport`, `isSuccessful` | Bir oyuncu cep boyutundan canlı ya da ölü çıktıktan hemen sonra olur. |
| **Oyuncu dolabı kullandı** | `player`, `locker`, `chamber`, `canOpen` | Bir oyuncu bir dolap gözünü kullandıktan hemen sonra olur. 'canOpen', gözün hareket edip edemediğini söyler. |
| **Oyuncu dolabı kullanırken** | `player`, `locker`, `chamber`, `canOpen` | Bir oyuncu bir dolap gözünü açmak ya da kapatmak için bastığında olur. Doğru kart olmadan izin vermek ya da engellemek için 'canOpen' değerini değiştir. Olayı iptal edersen gerçekleşmez. |
| **Oyuncu jeneratör kapağını açarken** | `player`, `generator`, `playDeniedAnimation` | Bir oyuncu kilidi açık bir jeneratörün kapağını açarken olur. İptal edersen kapak kapalı kalır; reddedildiğini göstermek için 'playDeniedAnimation' değerini açabilirsin. |
| **Oyuncu jeneratör kapağını açtı** | `player`, `generator` | Bir oyuncu jeneratörün kapağını açtıktan hemen sonra olur. |
| **Oyuncu jeneratör kapağını kapattı** | `player`, `generator` | Bir oyuncu jeneratörün kapağını kapattıktan hemen sonra olur. |
| **Oyuncu jeneratör kapağını kapatırken** | `player`, `generator`, `playDeniedAnimation` | Bir oyuncu jeneratörün kapağını kapattığında olur. İptal edersen kapak açık kalır. |
| **Oyuncu jeneratöre dokundu** | `player`, `generator`, `colliderId` | Bir oyuncu jeneratörün kapak, kol ya da durdurma düğmesi gibi herhangi bir yerine bastıktan sonra olur. Parça hangisi olduğunu söyler. |
| **Oyuncu jeneratöre dokunurken** | `player`, `generator`, `colliderId` | Bir oyuncu jeneratörün kapak, kol ya da durdurma düğmesi gibi herhangi bir yerine bastığında olur. Olayı iptal edersen gerçekleşmez. |
| **Oyuncu jeneratörü durdurdu** | `player`, `generator` | Bir oyuncu bir jeneratörün şarjını durdurduktan hemen sonra olur. |
| **Oyuncu jeneratörü durdururken** | `player`, `generator` | Bir oyuncu hâlâ şarj olan bir jeneratörü durdurduğunda olur. İptal edersen şarj sürer. |
| **Oyuncu jeneratörü çalıştırdı** | `player`, `generator` | Bir oyuncu jeneratörü şarj etmeye başladıktan hemen sonra olur. |
| **Oyuncu jeneratörü çalıştırırken** | `player`, `generator` | Bir oyuncu jeneratörü şarj etmek için kolu çevirdiğinde olur. Şarj biraz sürer ve durdurulabilir. Olayı iptal edersen gerçekleşmez. |
| **Oyuncu jeneratörün kilidini açarken** | `player`, `generator`, `canOpen` | Bir oyuncu, doğru kartı olsun olmasın bir jeneratörün kilidini açmaya çalıştığında olur. İzin vermek ya da reddetmek için 'canOpen' değerini değiştir. Olayı iptal edersen gerçekleşmez. |
| **Oyuncu jeneratörün kilidini açtı** | `player`, `generator` | Bir oyuncu jeneratörün kilidini kartla açtıktan hemen sonra olur. |
| **Oyuncu tesla kapısını tetikledi** | `player`, `tesla` | Bir oyuncu bir tesla kapısını ateşlettikten hemen sonra olur. |
| **Oyuncu tesla kapısını tetiklerken** | `player`, `tesla` | Bir oyuncu bir tesla kapısını ateşletecek kadar yaklaştığında olur. İptal edersen kapı o oyuncu için ateşlemez; orada durduğu sürece tekrar tekrar sorar. |
| **Oyuncu ısınmakta olan bir tesla kapısının yanında** | `player`, `tesla` | Bir oyuncu henüz ateşlemeyen bir tesla kapısının yakınındayken tekrar tekrar olur. İptal edersen kapı o oyuncu için uykuda kalır. *(gelişmiş)* |
| **Oyuncular bir tehlikenin içinde duruyor** | `affectedPlayers`, `hazard` | Zararlı bir alanın içinde en az bir oyuncu dururken saniyede birçok kez olur. Liste, içindeki herkesi kapsar. *(gelişmiş)* |
| **Tesla kapısı ısınmaya başladı** | `player`, `tesla` | Bir oyuncu yaklaştığı için bir tesla kapısı ısınmaya başladığında bir kez olur. *(gelişmiş)* |
| **Yetkili atış hedefinin düğmesine basarken** | `player`, `shootingTarget` | Tesis yönetme yetkisi olan bir yetkili, bir atış hedefinin düğmesine bastığında olur. Diğer oyuncular bu düğmelere basamaz. Olayı iptal edersen gerçekleşmez. |
| **Yetkili atış hedefinin düğmesine bastı** | `player`, `shootingTarget` | Bir yetkili bir atış hedefinin düğmesine bastıktan hemen sonra olur. |

### Raunt

| Olay | Verdikleri | Ne yapar |
|---|---|---|
| **Bir takım hedefi tamamlandı** | `player`, `faction`, `influenceToGrant`, `timeToGrant`, `sendToPlayers` | Herhangi bir takım hedefi sayıldıktan ve ödülü verildikten hemen sonra olur. |
| **Bir takım hedefi tamamlanırken** | `player`, `faction`, `influenceToGrant`, `timeToGrant`, `sendToPlayers` | Herhangi bir takım hedefi sayılmadan hemen önce olur. Takım nüfuz kazanır ve sıradaki takviye dalgası öne çekilir; ikisini de değiştirebilirsin. Olayı iptal edersen gerçekleşmez. |
| **Düşman öldürme hedefi tamamlandı** | `target`, `player`, `faction`, `influenceToGrant`, `timeToGrant`, `sendToPlayers` | Bir düşman öldürme ödülü verildikten hemen sonra olur. |
| **Düşman öldürme hedefi tamamlanırken** | `target`, `player`, `faction`, `influenceToGrant`, `timeToGrant`, `sendToPlayers` | İnsan takımlarından biri bir düşman öldürdüğü için ödüllendirilmeden hemen önce olur. Olayı iptal edersen gerçekleşmez. |
| **Jeneratör hedefi tamamlandı** | `generator`, `player`, `faction`, `influenceToGrant`, `timeToGrant`, `sendToPlayers` | Bir jeneratör açıldığında verilen ödül verildikten hemen sonra olur. |
| **Jeneratör hedefi tamamlanırken** | `generator`, `player`, `faction`, `influenceToGrant`, `timeToGrant`, `sendToPlayers` | Bir jeneratörü çalıştıran oyuncunun takımı ödüllendirilmeden hemen önce olur. Rauntta SCP-079 yoksa ödül sıfırdır. Olayı iptal edersen gerçekleşmez. |
| **Kaçış hedefi tamamlandı** | `oldRole`, `newRole`, `player`, `faction`, `influenceToGrant`, `timeToGrant`, `sendToPlayers` | Bir kaçışın ödülü verildikten hemen sonra olur. |
| **Kaçış hedefi tamamlanırken** | `oldRole`, `newRole`, `player`, `faction`, `influenceToGrant`, `timeToGrant`, `sendToPlayers` | Bir oyuncu tesisten kaçtığında yeni takımına verilen ödülden hemen önce olur. Olayı iptal edersen gerçekleşmez. |
| **Oyuncu sayısı bir sayıya ulaşınca** | `count` | Lobideki ve raunttaki herkesi sayar. 'Çıkınca' sayı bu kadar ya da fazla olunca, 'Düşünce' bu kadar ya da az olunca çalışır. |
| **Raunt başladı** |  | Raunt başladığı anda olur. Roller bundan hemen sonra dağıtılır; eşya vermeden önce bir saniye bekle ya da rol değişimi olayını kullan. |
| **Raunt başlamak üzereyken** |  | Lobi geri sayımı bittiğinde ya da bir yetkili rauntu zorla başlattığında olur. İptal edersen yalnızca zorla başlatma durur; herkesi lobide tutmak için 'Lobiyi kilitle' bloğunu kullan. |
| **Raunt bir süre sürünce** | `elapsed` | Her rauntta bir kez çalışır. Süre geçtikten sonra başlayan script için çalışmaz. |
| **Raunt bitmek üzereyken** | `leadingTeam` | Bir taraf kazandığında ve raunt kapanmak üzereyken olur. Kazananı değiştirebilirsin. İptal edersen raunt sürer; oyun birkaç saniye sonra tekrar sorar. |
| **Raunt bitti** | `leadingTeam`, `showSummary` | Raunt bittikten ve özet göründükten hemen sonra olur. Kimin kazandığını söyler. |
| **Raunt yeniden başlıyor** |  | Sunucu sonraki raunt için yeniden başlatmaya geçtiği anda, bu raundun her şeyi silinmeden hemen önce olur. Yalnızca paket scriptleri bunu alır. |
| **SCP eşyası hedefi tamamlandı** | `item`, `player`, `faction`, `influenceToGrant`, `timeToGrant`, `sendToPlayers` | Bir SCP eşyası alma ödülü verildikten hemen sonra olur. |
| **SCP eşyası hedefi tamamlanırken** | `item`, `player`, `faction`, `influenceToGrant`, `timeToGrant`, `sendToPlayers` | Bir insan takımı, bir SCP eşyasını ilk kez aldığı için ödüllendirilmeden hemen önce olur; şeker torbası sayılmaz. Olayı iptal edersen gerçekleşmez. |
| **SCP'ye hasar hedefi tamamlandı** | `target`, `player`, `faction`, `influenceToGrant`, `timeToGrant`, `sendToPlayers` | Bir SCP'nin canının onda birini daha götürmenin ödülü verildikten hemen sonra olur. |
| **SCP'ye hasar hedefi tamamlanırken** | `target`, `player`, `faction`, `influenceToGrant`, `timeToGrant`, `sendToPlayers` | İnsanlar bir SCP'nin canının onda birini daha götürdüğünde, ödülü verilmeden hemen önce olur. Hedef, hasar alan SCP'dir. Olayı iptal edersen gerçekleşmez. |
| **Sunucu oyuncuları bekliyor** |  | Sunucu yeni bir raunt için hazır olup lobide beklerken bir kez olur. Harita vardır ama raunt başlamamıştır. |
| **Sunucu raundun bitip bitemeyeceğini denetliyor** | `canEnd` | Raunt sürerken, oyun yalnızca bir tarafın kalıp kalmadığını denetlerken birkaç saniyede bir olur. Raundun sürmesi için 'canEnd' değerini hayır, bitmesi için evet yap. *(gelişmiş)* |

### Takviye dalgaları

| Olay | Verdikleri | Ne yapar |
|---|---|---|
| **Bir takviye dalgası geldi** | `wave`, `players` | Bir takviye dalgası geldikten hemen sonra olur. Dalgaya ve ona katılan oyunculara ulaşırsın. |
| **Bir takviye dalgası gelirken** | `wave`, `spawningPlayers` | Ölü oyuncular yeni takıma dönüştürülmek üzereyken olur. Dalgaya ve aldığı oyunculara ulaşırsın. İptal edersen kimse gelmez: dalga harcanmış olur. |
| **Bir takım nüfuz kilometre taşına ulaştı** | `faction`, `threshold`, `milestoneIndex` | Bir takım nüfuz kilometre taşına ulaştıktan hemen sonra olur. |
| **Bir takım nüfuz kilometre taşına ulaşırken** | `faction`, `threshold`, `milestoneIndex` | Bir takım yeterli nüfuz toplayıp bir kilometre taşına ulaştığında olur; sıradaki takviye dalgası için bonus verir. Olayı iptal edersen gerçekleşmez. |
| **Bir takımın nüfuzu değişirken** | `faction`, `influence` | Bir takım nüfuz kazandığında ya da kaybettiğinde olur; bu, sıradaki takviye dalgasının gücünü belirler. Yeni değeri değiştirebilirsin. Olayı iptal edersen gerçekleşmez. |
| **Bir takımın nüfuzu değişti** | `faction`, `influence` | Bir takımın nüfuzu değiştikten hemen sonra olur. |
| **Sıradaki takviye dalgası seçildi** | `wave` | Oyun sıradaki takımı seçtikten hemen sonra olur. |
| **Sıradaki takviye dalgası seçilirken** |  | Bir sayaç dolduğunda ve oyun sıradaki takımı seçerken, gelişi duyurulmadan önce olur. İptal edersen dalga bekler: izin verene kadar oyun hemen tekrar sorar. |

### Warhead ve dekontaminasyon

| Olay | Verdikleri | Ne yapar |
|---|---|---|
| **Hafif Muhafaza dekontaminasyon uyarısı** | `phase` | Anons sistemi yaklaşan dekontaminasyon için her uyardığında olur. 'phase' değeri, 0'dan başlayarak kaçıncı uyarı olduğunu söyler. |
| **Hafif Muhafaza dekontaminasyonu başladı** |  | Hafif Muhafaza Bölgesi'nin dekontaminasyonu başladıktan hemen sonra olur. |
| **Hafif Muhafaza dekontaminasyonu başlamak üzereyken** |  | Hafif Muhafaza Bölgesi'nin dekontaminasyonu başlamak üzereyken olur; kapılar kilitlenir ve bölge gazla dolar. Olayı iptal edersen gerçekleşmez. |
| **Koruma kapısı hareket ederken** | `blastDoor`, `newState` | Yüzeydeki büyük koruma kapıları, örneğin warhead patlamadan hemen önce, açıldığında ya da kapandığında olur. Açılıyorlarsa 'newState' değeri evettir. Olayı iptal edersen gerçekleşmez. |
| **Koruma kapısı hareket etti** | `blastDoor`, `newState` | Koruma kapıları açıldıktan ya da kapandıktan hemen sonra olur. |
| **Oyuncu warhead düğmesinin kapağını açarken** | `player`, `canOpen` | Bir oyuncu yüzeydeki warhead düğmesinin kapağını açmaya çalıştığında olur; doğru kartı yoksa olay iptal edilmiş olarak başlar. İptal edersen kapak kapalı kalır; olaya izin verirsen yine de açılır. |
| **Oyuncu warhead düğmesinin kapağını açtı** | `player` | Bir oyuncu warhead düğmesinin koruyucu kapağını açtıktan hemen sonra olur. |
| **Oyuncu warhead kolunu çekerken** | `player`, `enabled` | Bir oyuncu warhead silosundaki panelin kolunu oynattığında olur. 'enabled' değeri kolun yeni konumudur. Olayı iptal edersen gerçekleşmez. |
| **Oyuncu warhead kolunu çekti** | `player`, `enabled` | Bir oyuncu warhead panelinin kolunu oynattıktan hemen sonra olur. |
| **Warhead geri sayımı başladı** | `isAutomatic`, `suppressSubtitles`, `player` | Warhead geri sayımı başladıktan hemen sonra olur. Kendiliğinden başladıysa oyuncu sunucunun kendisidir. |
| **Warhead geri sayımı başlarken** | `isAutomatic`, `suppressSubtitles`, `player` | Biri warhead düğmesine bastığında ya da otomatik geri sayım başladığında, sayım işlemeden önce olur. Kendiliğinden başladıysa oyuncu sunucunun kendisidir. Olayı iptal edersen gerçekleşmez. |
| **Warhead geri sayımı durduruldu** | `player` | Çalışan bir warhead sayımı durdurulduktan hemen sonra olur. |
| **Warhead geri sayımı durdurulurken** | `player` | Biri çalışan bir warhead sayımını durdurmaya çalıştığında olur; son 10 saniyede durdurulamaz. İptal edersen sayım sürer. |
| **Warhead patladı** | `player` | Warhead patlayıp tesis yok edildikten hemen sonra olur. |
| **Warhead patlamak üzereyken** | `player` | Geri sayım sıfıra ulaştığında, hâlâ tesisin içinde olan herkes ölmeden hemen önce olur. İptal edersen warhead sıfırda bekler ve her an tekrar sorar. |
| **Ölü adam anahtarı başladı** |  | Ölü adam anahtarı warhead'i başlattıktan hemen sonra olur. Durdurulamaz. |
| **Ölü adam anahtarı başlamak üzereyken** |  | İki tarafın da birkaç dakikadır takviyesi kalmadığında ve oyun warhead'i kendisi başlatmak üzereyken olur (ölü adam anahtarı). İptal edersen bekleme süresi baştan başlar. |

### SCP-914

| Olay | Verdikleri | Ne yapar |
|---|---|---|
| **Bir oyuncunun envanterindeki eşya yükseltildi** | `oldItemType`, `knobSetting`, `item`, `player` | Envanterdeki bir eşya yükseltildikten hemen sonra olur. Yeni eşyaya ve önceki türüne ulaşırsın. |
| **Bir oyuncunun envanterindeki eşya yükseltilirken** | `knobSetting`, `item`, `player` | SCP-914 çalışırken giriş kabininde duran bir oyuncunun envanterindeki her eşya için olur. Onun için ayarı değiştirebilirsin. Olayı iptal edersen gerçekleşmez. |
| **Kabindeki bir oyuncu yükseltildi** | `newPosition`, `knobSetting`, `player` | Kabindeki bir oyuncu SCP-914'ten geçtikten hemen sonra olur. |
| **Kabindeki bir oyuncu yükseltilirken** | `newPosition`, `knobSetting`, `player` | SCP-914 çalışırken giriş kabininde duran her oyuncu için olur. Çıkacakları yeri değiştirebilirsin. Olayı iptal edersen gerçekleşmez. |
| **SCP-914 ayarı değişirken** | `oldKnobSetting`, `knobSetting`, `player` | Bir oyuncu SCP-914'ün düğmesini çevirdiğinde olur. Başka bir ayar seçebilirsin. Olayı iptal edersen gerçekleşmez. |
| **SCP-914 ayarı değişti** | `oldKnobSetting`, `knobSetting`, `player` | SCP-914'ün düğmesi çevrildikten hemen sonra olur. Eski ve yeni ayara ulaşırsın. |
| **SCP-914 çalışmaya başladı** | `knobSetting`, `player` | Makine çalıştırıldıktan hemen sonra olur. Eşyalar birkaç saniye sonra değişir; onları görmek için yükseltme olaylarını kullan. |
| **SCP-914 çalıştırılırken** | `knobSetting`, `player` | Bir oyuncu SCP-914'ün başlat düğmesine bastığında olur. Kullanılacak ayarı değiştirebilirsin. İptal edersen makine çalışmaz. |
| **SCP-914'te tarif kullanılınca** | `player`, `input`, `output`, `recipe`, `setting` | SCP-914 bir eşyayı kendi kuralları yerine senin tariflerinden biriyle işleyince çalışır. Yerdeki eşyalarda 'player' boştur. |
| **Yerdeki bir eşya yükseltildi** | `oldItemType`, `newPosition`, `knobSetting`, `pickup` | Yerdeki bir eşya yükseltildikten hemen sonra olur. Yeni eşyaya ve önceki türüne ulaşırsın. |
| **Yerdeki bir eşya yükseltilirken** | `newPosition`, `knobSetting`, `pickup` | SCP-914 çalışırken giriş kabininde duran her eşya için olur. Sonucun yerini ya da ayarı değiştirebilirsin. Olayı iptal edersen gerçekleşmez. |

### SCP yetenekleri

| Olay | Verdikleri | Ne yapar |
|---|---|---|
| **Bir SCP'nin hume kalkanı kırıldı** | `player` | Bir SCP'nin hume kalkanı sıfıra düştüğünde olur. Kalkan geri gelene kadar SCP'nin canı hasar alır. |
| **Bir oyuncu SCP-173'e bakmaya başladı** | `target`, `player` | Bir oyuncu SCP-173'e bakmaya başladıktan hemen sonra olur. Hedef bakan kişidir. *(gelişmiş)* |
| **Bir oyuncu SCP-173'e bakmaya başlarken** | `target`, `player` | Bir oyuncunun gözü SCP-173'e değdiğinde olur; SCP-173 o zaman hareket edemez. Hedef bakan kişidir. İptal edersen bu kişi SCP-173'ü durdurmaz. *(gelişmiş)* |
| **Bir oyuncu SCP-173'e bakmayı bıraktı** | `target`, `player` | Bir oyuncu SCP-173'e bakmayı bıraktıktan hemen sonra olur. Hedef, bakmayı bırakan kişidir. *(gelişmiş)* |
| **Bir oyuncu SCP-173'e bakmayı bırakırken** | `target`, `player` | Bir oyuncu başka yöne baktığında ya da SCP-173'ü artık göremediğinde olur. Hedef, bakmayı bırakan kişidir. İptal edersen SCP-173'ü durdurmaya devam eder. *(gelişmiş)* |
| **SCP-049 Doktor'un Çağrısı'nı kullandı** | `player` | SCP-049 Doktor'un Çağrısı'nı kullandıktan hemen sonra olur. |
| **SCP-049 Doktor'un Çağrısı'nı kullanırken** | `player` | SCP-049 Doktor'un Çağrısı'nı kullandığında olur: zombileri 20 saniye boyunca onun yerini görür, 10 metre yakınında olanların hume kalkanı yeniden dolar. Olayı iptal edersen gerçekleşmez. |
| **SCP-049 bir cesedi diriltmeye başlarken** | `canResurrect`, `ragdoll`, `target`, `player` | SCP-049 bir cesedi diriltmeye başladığında olur; bu birkaç saniye sürer. İzin verebilir ya da engelleyebilirsin. Olayı iptal edersen gerçekleşmez. |
| **SCP-049 bir cesedi diriltti** | `target`, `player` | Ölü bir oyuncu SCP-049-2 olarak geri döndükten hemen sonra olur. Hedef, diriltilen oyuncudur. |
| **SCP-049 bir oyuncuya dokundu** | `player`, `target`, `attacker`, `instantKill`, `isSenseTarget` | SCP-049 bir oyuncuya dokunduktan hemen sonra olur. Dokunuşun anında öldürüp öldürmediğini ve kurbanın Sense ile işaretlenip işaretlenmediğini söyler. |
| **SCP-049 bir oyuncuya dokunurken** | `player`, `target`, `attacker`, `instantKill`, `isSenseTarget`, `cooldownTime` | SCP-049 dokunuşuyla bir oyuncuya vurduğunda olur. Anında öldürüp öldürmeyeceğine karar verebilir ve bekleme süresini değiştirebilirsin. Olayı iptal edersen gerçekleşmez. |
| **SCP-049 bir oyuncuyu sezdi** | `target`, `player` | SCP-049 bir oyuncuyu Sense ile işaretledikten hemen sonra olur. |
| **SCP-049 bir oyuncuyu sezerken** | `target`, `player` | SCP-049 Sense yeteneğiyle baktığı oyuncuyu işaretlediğinde olur. Başka bir hedef seçebilirsin. Olayı iptal edersen gerçekleşmez. |
| **SCP-049 cesedi diriltmeyi bitirirken** | `ragdoll`, `target`, `player` | Diriltme tamamlandığında ve ölü oyuncu SCP-049-2 olarak geri dönmek üzereyken olur. Kimin döneceğini seçebilirsin. Olayı iptal edersen gerçekleşmez. |
| **SCP-049 sezdiği oyuncuyu kaybetti** | `player`, `target` | Sense işareti öldürme olmadan bittiğinde olur: süre dolmuş, SCP-049 oyuncuyu gözden kaybetmiş ya da başka birine vurmuştur. |
| **SCP-049 sezdiği oyuncuyu öldürdü** | `player`, `target` | SCP-049, Sense ile işaretlediği oyuncuyu öldürdüğünde olur. |
| **SCP-049-2: bakış süresi değişti** | `player`, `isLooking` | Bir zombiye bakılırken ya da bakış kesilirken olur. |
| **SCP-079 bir bölgenin ışığını keserken** | `player`, `zone` | SCP-079 tesisin bir bölgesinin tüm ışıklarını bir süreliğine kapattığında olur. Olayı iptal edersen gerçekleşmez. |
| **SCP-079 bir bölgenin ışığını kesti** | `player`, `zone` | SCP-079 bir bölgenin tüm ışıklarını kapattıktan hemen sonra olur. |
| **SCP-079 bir kapının kilidini açarken** | `player`, `door` | SCP-079'un kilitlediği bir kapının kilidi açılırken olur: SCP-079 bırakmış, enerjisi bitmiş ya da kapıyı gözden kaybetmiştir. Olayı iptal edersen gerçekleşmez. |
| **SCP-079 bir kapının kilidini açtı** | `player`, `door` | SCP-079 bir kapının kilidini açtıktan hemen sonra olur. |
| **SCP-079 bir kapıyı kilitledi** | `player`, `door` | SCP-079 bir kapıyı kilitledikten hemen sonra olur. |
| **SCP-079 bir kapıyı kilitlerken** | `player`, `door` | SCP-079 yeteneğiyle bir kapıyı kilitlediğinde olur. Olayı iptal edersen gerçekleşmez. |
| **SCP-079 bir odanın ışığını keserken** | `player`, `lightsController`, `room` | SCP-079 bir odanın ışıklarını bir süreliğine kapattığında olur. Olayı iptal edersen gerçekleşmez. |
| **SCP-079 bir odanın ışığını kesti** | `player`, `lightsController`, `room` | SCP-079 bir odanın ışıklarını kapattıktan hemen sonra olur. |
| **SCP-079 bir odayı kilitledi** | `player`, `room` | SCP-079 bir odayı kilitledikten hemen sonra olur. |
| **SCP-079 bir odayı kilitlerken** | `player`, `room` | SCP-079 bir odanın tüm kapılarını aynı anda kapatıp kilitlediğinde olur. Olayı iptal edersen gerçekleşmez. |
| **SCP-079 bir tesla kapısını ateşledi** | `player`, `tesla` | SCP-079 bir tesla kapısını ateşlettikten hemen sonra olur. |
| **SCP-079 bir tesla kapısını ateşlerken** | `player`, `tesla` | SCP-079 bir tesla kapısını kendi başına ateşlettiğinde olur. Olayı iptal edersen gerçekleşmez. |
| **SCP-079 bir yeri işaretledi** | `player`, `position`, `normal`, `pingType` | SCP-079 diğer SCP'ler için bir yeri işaretledikten hemen sonra olur. |
| **SCP-079 bir yeri işaretlerken** | `player`, `position`, `normal`, `pingType` | SCP-079 diğer SCP'ler için bir yeri işaretlediğinde olur. İşaretin yerini ya da türünü değiştirebilirsin. Olayı iptal edersen gerçekleşmez. |
| **SCP-079 deneyim kazandı** | `player`, `amount`, `reason`, `subject` | SCP-079 deneyim puanı kazandıktan hemen sonra olur. |
| **SCP-079 deneyim kazanırken** | `player`, `amount`, `reason`, `subject` | SCP-079 örneğin yakındaki bir öldürme için deneyim puanı kazandığında olur. Miktarı ve sebebi değiştirebilirsin. Olayı iptal edersen gerçekleşmez. |
| **SCP-079 kamera değiştirdi** | `player`, `camera` | SCP-079 başka bir kameraya geçtikten hemen sonra olur. |
| **SCP-079 kamera değiştirirken** | `player`, `camera` | SCP-079 başka bir kameraya geçtiğinde olur. Farklı bir kamera seçebilirsin. Olayı iptal edersen gerçekleşmez. |
| **SCP-079 oda kilidini kaldırdı** | `player`, `room` | SCP-079 bir oda kilidini kaldırdıktan hemen sonra olur. |
| **SCP-079 oda kilidini kaldırırken** | `player`, `room` | SCP-079'un bir oda kilidi, SCP-079 kaldırdığı ya da süresi dolduğu için bitmek üzereyken olur. İptal edersen oda kilitli kalır. |
| **SCP-079 yeni bir seviyeye ulaştı** | `player`, `tier` | SCP-079 bir sonraki seviyeye ulaştıktan hemen sonra olur. |
| **SCP-079 yeni bir seviyeye ulaşırken** | `player`, `tier` | SCP-079'un bir sonraki seviye için yeterli deneyimi olduğunda olur; yeni yetenekler açılır. Olayı iptal edersen gerçekleşmez. |
| **SCP-079 yeniden hapsedildi** | `player`, `activator` | SCP-079 yeniden hapsedildikten hemen sonra olur. 'activator', düğmenin camını kıran oyuncudur; kimse kırmadıysa boştur. |
| **SCP-079 yeniden hapsedilirken** | `player`, `activator` | Aşırı yükleme SCP-079'u yok etmek üzereyken olur: tüm jeneratörler açılıp biri odasındaki düğmeye bastığında ya da geriye tek SCP o kaldığında. İptal edersen SCP-079 hayatta kalır. |
| **SCP-079: başka bir hoparlöre geçti** | `player`, `speaker` | SCP-079 konuştuğu hoparlörü değiştirince olur. |
| **SCP-079: harita açıldı ya da kapandı** | `player`, `active` | SCP-079 haritasını açınca ya da kapatınca olur. |
| **SCP-079: sinyal kayboldu ya da döndü** | `player`, `projectile`, `lost`, `lockoutDuration` | SCP-079 sinyalini kaybettikten ya da geri aldıktan sonra olur. |
| **SCP-079: sinyal kaybolmak ya da dönmek üzereyken** | `player`, `projectile`, `currentlyLost`, `lockoutDuration` | Bir SCP-2176 lambası SCP-079 bağlantısını kesmek üzereyken ya da sinyal dönmek üzereyken olur. Olayı iptal edersen gerçekleşmez. |
| **SCP-079: tarama başladı** | `player`, `teams`, `zones` | SCP-079 seçilen takım ve bölgeler için tarama başlatınca olur. |
| **SCP-079: tarama birini buldu** | `player`, `teams`, `zones`, `target` | SCP-079 taraması bir oyuncu bulunca olur; bulunan oyuncu hedef olarak verilir. |
| **SCP-079: tarama geri sayımı yeniden başladı** | `player`, `teams`, `zones`, `cooldown` | Sonraki taramanın bekleme süresi baştan başlayınca olur. |
| **SCP-079: tarama kimseyi bulamadı** | `player`, `teams`, `zones` | SCP-079 taraması kimseyi bulamayınca olur. |
| **SCP-079: taranacak bölgeyi seçti** | `player`, `zone`, `active` | SCP-079 tarama menüsünde bir bölgeyi işaretleyince ya da işareti kaldırınca olur. |
| **SCP-079: taranacak takımı seçti** | `player`, `team`, `active` | SCP-079 tarama menüsünde bir takımı işaretleyince ya da işareti kaldırınca olur. |
| **SCP-079: yedek güç değişmek üzereyken** | `player`, `previousAux`, `newAux` | SCP-079 yedek gücü değişmeden önce olur. Çok sık olur. Olayı iptal edersen gerçekleşmez. |
| **SCP-079: yedek güç değişti** | `player`, `previousAux`, `newAux` | SCP-079 yedek gücü değiştikten sonra olur. Çok sık olur. |
| **SCP-096 bir cama saldırdı** | `player`, `window`, `attackType` | SCP-096 bir cama vurduktan sonra olur. İptal etmek burada bir şey değiştirmez, cama çoktan vurulmuştur. |
| **SCP-096 bir cama saldırmak üzereyken** | `player`, `window`, `attackType` | SCP-096 öfkesiyle bir cama vurmadan önce olur. Olayı iptal edersen gerçekleşmez. |
| **SCP-096 bir kapıya saldırdı** | `player`, `door`, `attackType` | SCP-096 bir kapıya vurduktan sonra olur. |
| **SCP-096 bir kapıya saldırmak üzereyken** | `player`, `door`, `attackType` | SCP-096 öfkesiyle bir kapıya vurmadan önce olur. Olayı iptal edersen gerçekleşmez. |
| **SCP-096 bir kapıyı zorla açarken** | `player`, `gate` | SCP-096 öfkeliyken büyük bir kapıyı söküp açtığında olur. Olayı iptal edersen gerçekleşmez. |
| **SCP-096 bir kapıyı zorla açtı** | `player`, `gate` | SCP-096 bir kapıyı zorla açtıktan hemen sonra olur. |
| **SCP-096 bir oyuncuya saldırdı** | `player`, `target`, `isTracked`, `attackType`, `attacker` | SCP-096 bir oyuncuya vurduktan sonra olur. |
| **SCP-096 bir oyuncuya saldırmak üzereyken** | `player`, `target`, `isTracked`, `attackType`, `attacker` | SCP-096 öfkesiyle bir oyuncuya vurmadan önce olur. Olayı iptal edersen gerçekleşmez. |
| **SCP-096 hamle yaparken** | `player` | SCP-096 öfkeliyken ileri doğru hamle yapmaya başladığında olur. Olayı iptal edersen gerçekleşmez. |
| **SCP-096 hamle yaptı** | `player` | SCP-096 hamleye başladıktan hemen sonra olur. |
| **SCP-096 yeni bir hedef edindi** | `player`, `target`, `wasLooking` | Bir oyuncu SCP-096'nın hedefi olduktan hemen sonra olur. |
| **SCP-096 yeni bir hedef edinirken** | `player`, `target`, `wasLooking` | Bir oyuncu SCP-096'nın yüzünü gördüğünde ya da ona zarar verdiğinde ve avlayacağı oyunculardan biri olurken olur. İptal edersen o oyuncu bağışlanır. |
| **SCP-096 yeniden ağlamaya başladı** | `player` | SCP-096 yüzünü kapatmayı bıraktıktan hemen sonra olur. |
| **SCP-096 yeniden ağlamaya başlarken** | `player` | SCP-096 yüzünü kapatmayı bırakıp normale döndüğünde olur. Olayı iptal edersen gerçekleşmez. |
| **SCP-096 yüzünü kapattı** | `player` | SCP-096 yüzünü kapattıktan hemen sonra olur. |
| **SCP-096 yüzünü kapatırken** | `player` | SCP-096 gözyaşlarını tutmak için yüzünü kapattığında olur; bu sırada kalkanı daha hızlı yenilenir. Olayı iptal edersen gerçekleşmez. |
| **SCP-096 öfkelendi** | `player`, `initialDuration` | SCP-096 öfkelendikten hemen sonra olur. |
| **SCP-096 öfkelenirken** | `player`, `initialDuration` | SCP-096 yüzünü görenleri öldürmek için öfkelenmeye başladığında olur. Öfkenin başlangıç süresini değiştirebilirsin. Olayı iptal edersen gerçekleşmez. |
| **SCP-096'nın ruh hali değişirken** | `player`, `state` | SCP-096 sakin, üzgün, öfkeli ve sakinleşiyor durumları arasında geçiş yaptığında olur. Başka bir durum seçebilirsin. Olayı iptal edersen gerçekleşmez. |
| **SCP-096'nın ruh hali değişti** | `player`, `state` | SCP-096'nın ruh hali değiştikten hemen sonra olur. |
| **SCP-106 bir oyuncuyu yakaladı** | `player`, `target`, `attacker` | SCP-106 bir oyuncuyu cep boyutuna sürükledikten hemen sonra olur. |
| **SCP-106 bir oyuncuyu yakalarken** | `player`, `target`, `attacker` | SCP-106 zaten çürümekte olan bir oyuncuya, yani ikinci kez vurup onu cep boyutuna sürüklemek üzereyken olur. İptal edersen oyuncu kurtulur. |
| **SCP-106 bir yere atladı** | `player`, `originalPosition` | SCP-106 Hunter Atlas ile ışınlandıktan hemen sonra olur. Nereden geldiğini bilir. |
| **SCP-106 bir yere atlarken** | `player`, `destinationPosition` | SCP-106 Hunter Atlas ile seçtiği bir noktaya atlayacağı zaman olur. 'destinationPosition' değerini değiştirebilirsin. Olayı iptal edersen gerçekleşmez. |
| **SCP-106 saldırdı** | `player`, `target`, `isTraumatized`, `isCorroding`, `attacker` | SCP-106 bir oyuncuya vurduktan sonra olur. |
| **SCP-106 saldırmak üzereyken** | `player`, `target`, `isTraumatized`, `isCorroding`, `attacker` | SCP-106 bir oyuncuya vurmadan önce olur. Olayı iptal edersen gerçekleşmez. |
| **SCP-106 takip kipini değiştirdi** | `isStalkActive`, `player` | SCP-106 takip yeteneğini açıp kapattıktan hemen sonra olur. |
| **SCP-106 takip kipini değiştirirken** | `isStalkActive`, `player` | SCP-106 takip yeteneğini açıp kapattığında olur. 'isStalkActive' değeri yeni durumdur. Olayı iptal edersen gerçekleşmez. |
| **SCP-106 yere batarken ya da çıkarken** | `isSubmerging`, `player` | SCP-106 yere battığında ya da yeniden çıktığında olur. 'isSubmerging' değeri hangisi olduğunu söyler. Olayı iptal edersen gerçekleşmez. |
| **SCP-106 yere battı ya da çıktı** | `isSubmerging`, `player` | SCP-106 yere battıktan ya da yeniden çıktıktan hemen sonra olur. |
| **SCP-106'nın gücü değişirken** | `oldValue`, `value`, `player` | SCP-106'nın yeteneklere harcadığı enerji değiştiğinde olur. Değer 0 (boş) ile 1 (dolu) arasındadır; yeni değeri değiştirebilirsin. Olayı iptal edersen gerçekleşmez. *(gelişmiş)* |
| **SCP-106'nın gücü değişti** | `oldValue`, `value`, `player` | SCP-106'nın enerjisi değiştikten hemen sonra olur. Enerji dolarken çok sık çalışır. *(gelişmiş)* |
| **SCP-127 bir şey söyledi** | `scp127Item`, `voiceLine`, `priority` | SCP-127 bir ses satırını söyledikten hemen sonra olur. |
| **SCP-127 bir şey söylerken** | `scp127Item`, `voiceLine`, `priority` | Konuşan silah SCP-127 bir ses satırını söylemek üzereyken olur. Başka bir satır seçebilir ya da susturabilirsin. Olayı iptal edersen gerçekleşmez. |
| **SCP-127 deneyim kazandı** | `scp127Item`, `experienceGain` | SCP-127 deneyim kazandıktan hemen sonra olur. |
| **SCP-127 deneyim kazanırken** | `scp127Item`, `experienceGain` | SCP-127 sahibinin eylemlerinden deneyim kazandığında olur. Miktarı değiştirebilirsin. Olayı iptal edersen gerçekleşmez. |
| **SCP-127 yeni bir seviyeye ulaştı** | `scp127Item`, `tier` | SCP-127 güçlendikten hemen sonra olur. |
| **SCP-127 yeni bir seviyeye ulaşırken** | `scp127Item`, `tier` | SCP-127 daha güçlenmek için yeterli deneyime ulaştığında olur. Olayı iptal edersen gerçekleşmez. |
| **SCP-173 bir boyun kırdı** | `player`, `target`, `attacker` | SCP-173 bir oyuncunun boynunu kırmaya çalıştıktan hemen sonra olur; hedef çoğu zaman ölmüştür. |
| **SCP-173 bir yere ışınlandı** | `player`, `position` | SCP-173 ileri atladıktan hemen sonra olur. |
| **SCP-173 bir yere ışınlanırken** | `player`, `position` | SCP-173 kimse bakmıyorken ileri atladığında olur. Varış noktasını değiştirebilirsin. Olayı iptal edersen gerçekleşmez. |
| **SCP-173 boyun kırarken** | `player`, `target`, `attacker` | SCP-173 bir oyuncunun boynuna saldırdığında olur. Başka bir hedef seçebilirsin. |
| **SCP-173 hızlı koşuya başladı ya da bıraktı** | `active`, `player` | SCP-173 çok hızlı koşusunu açıp kapattıktan hemen sonra olur. |
| **SCP-173 hızlı koşuya başlarken ya da bırakırken** | `active`, `player` | SCP-173 çok hızlı koşusunu açıp kapattığında olur. Olayı iptal edersen gerçekleşmez. |
| **SCP-173 ses çıkardı** | `soundId`, `player` | SCP-173 ses çıkardıktan hemen sonra olur. |
| **SCP-173 ses çıkarırken** | `soundId`, `player` | SCP-173 boyun kırma ya da ışınlanma gibi tipik bir ses çıkardığında olur. Başka bir ses seçebilirsin. Olayı iptal edersen gerçekleşmez. |
| **SCP-173 öfke izi bıraktı** | `tantrum`, `player` | SCP-173 bir öfke izi bıraktıktan hemen sonra olur. İzin kendisine ulaşabilirsin. |
| **SCP-173 öfke izi bırakırken** | `player` | SCP-173, içinden geçen oyuncuları yavaşlatan ve koşmalarını engelleyen bir iz bıraktığında olur. Olayı iptal edersen gerçekleşmez. |
| **SCP-3114 bir kılığa girdi** | `player`, `ragdoll` | SCP-3114 bir cesedin görünümüne büründükten hemen sonra olur. |
| **SCP-3114 bir kılığa girerken** | `player`, `ragdoll` | SCP-3114 bir cesedin görünümüne büründüğünde olur. İptal edersen iskelet hâlinde kalır. |
| **SCP-3114 boğmaya başladı** | `player`, `target`, `attacker` | SCP-3114 bir oyuncuyu boynundan yakaladıktan hemen sonra olur. |
| **SCP-3114 boğmaya başlarken** | `player`, `target`, `attacker` | SCP-3114 bir oyuncuyu boynundan yakaladığında olur. Hedef kurbandır. Olayı iptal edersen gerçekleşmez. |
| **SCP-3114 dans etmeye başladı** | `danceId`, `player` | İskelet dans etmeye başladıktan hemen sonra olur; 'danceId' hangi dans olduğunu söyler. |
| **SCP-3114 dans etmeye başlarken** | `player`, `danceId` | Boşta duran iskelet danslarından birine başlarken olur. Dansı numarasıyla, 'danceId' değeriyle seçebilirsin. Olayı iptal edersen gerçekleşmez. |
| **SCP-3114 kurbanını bıraktı** | `player`, `target`, `attacker` | SCP-3114 boğmayı bıraktıktan hemen sonra olur. |
| **SCP-3114 kurbanını bırakırken** | `player`, `target`, `attacker` | SCP-3114 boğmayı bırakırken olur: kendisi bırakmış, hasar almış, kurbanı uzaklaşmış ya da ölmüştür. İptal edersen boğmaya devam eder. |
| **SCP-3114 kılığını çıkardı** | `player`, `forced` | SCP-3114 kılığını çıkardıktan hemen sonra olur. 'forced' değeri sürenin dolup dolmadığını söyler. |
| **SCP-3114 kılığını çıkarırken** | `player`, `forced` | SCP-3114 iskelet hâlini yeniden gösterdiğinde olur; kendi isteğiyle ya da kılığın süresi dolduğu için. 'forced' değeri hangisi olduğunu söyler. Olayı iptal edersen gerçekleşmez. |
| **SCP-939 amnezi bulutunu istedi** | `player`, `targetState` | SCP-939 amnezi bulutu tuşuna basmaya başlayınca ya da bırakınca olur. |
| **SCP-939 atıldı** | `player`, `lungeState` | SCP-939 atıldıktan ya da indikten hemen sonra olur. |
| **SCP-939 atılırken** | `player`, `lungeState` | SCP-939 ileri atıldığında ve yere indiğinde olur. Durumu değiştirebilirsin. Olayı iptal edersen gerçekleşmez. |
| **SCP-939 bir oyuncuya saldırırken** | `target`, `player`, `attacker`, `damage` | SCP-939 bir oyuncuya pençeleriyle ya da atılarak vurduğunda olur. Hedefi ve hasarı değiştirebilirsin. Olayı iptal edersen gerçekleşmez. |
| **SCP-939 bir oyuncuya vurdu** | `player`, `target`, `attacker`, `damage` | SCP-939 bir oyuncuya vurduktan hemen sonra olur. |
| **SCP-939 bir sesi taklit ederken** | `player`, `selectedSequence`, `cooldownTime` | SCP-939 tesisteki sesleri taklit eden hazır seslerinden birini çaldığında olur. Sesi ve bekleme süresini seçebilirsin. Olayı iptal edersen gerçekleşmez. |
| **SCP-939 bir sesi taklit etti** | `player`, `playedSequence` | SCP-939 bir sesi taklit ettikten hemen sonra olur. |
| **SCP-939 odaklanmaya başladı ya da bıraktı** | `player`, `focusState` | SCP-939 odaklanmaya başladığında ya da bıraktığında olur: odaklanınca sessizce yerinde durur ve atılmaya hazır olur. |
| **SCP-939 unutturucu bulut bıraktı** | `player`, `amnesticCloud` | SCP-939 bir bulut bıraktıktan hemen sonra olur. Bulutun kendisine ulaşabilirsin. |
| **SCP-939 unutturucu bulut bırakırken** | `player` | SCP-939 oyunculara unutturan bir bulut bıraktığında olur. Olayı iptal edersen gerçekleşmez. |
| **SCP-953 bir oyuncuyu yakalayınca** | `player`, `target` | SCP-953'ün atılışı büyülenmiş bir oyuncuyu yakaladığında çalışır. Birkaç saniye içinde ona ne olacağını seçer. |
| **SCP-953 kılık değiştirince** | `player`, `role`, `revealed` | SCP-953 bir kılığa girmeye ya da gerçek hâlini göstermeye başladığında çalışır. |
| **SCP-953 kılık değiştirmek üzereyken** | `player`, `role` | SCP-953 menüsüyle ya da büyülemesiyle kılığa girmeden veya gerçek hâlini göstermeden önce çalışır. Engelleyebilirsin. Yakaladığı oyuncudan aldığı kılık buna dahil değildir. |
| **SCP-953 oyuncuları büyülemek üzereyken** | `player`, `targets` | SCP-953 kılığından çıkıp etrafındakileri sersemletmeden önce çalışır. Engelleyebilirsin. |
| **SCP-953 tilki avına başlayınca ya da bitirince** | `player`, `hunting` | SCP-953 daha hızlı koşmak için dört ayak üstüne indiğinde ve yeniden kalktığında çalışır. |
| **SCP-953 yakaladığı oyuncu için karar verince** | `player`, `decision` | SCP-953 yakaladığı oyuncuyu güç için öldürmeyi ya da onun kılığına girmeyi seçtiğinde çalışır. Oyuncu iki durumda da ölür. |
| **SCP-953'ün atılışı değişince** | `player`, `state`, `before` | SCP-953 atılışa hazırlandığında, sıçradığında, ıskaladığında, vurduğunda ya da birini yakaladığında çalışır. |
| **Zombi bir cesedi yemeye başladı** | `player`, `ragdoll` | SCP-049-2 bir cesedi yemeye başladıktan hemen sonra olur. |
| **Zombi bir cesedi yemeye başlarken** | `error`, `player`, `ragdoll` | SCP-049-2 bir cesedi yemeye çalıştığında, izin verilmese bile olur (canı dolu, ceset zaten yenmiş). İptal edersen yemek olmaz; 'error' değerini 'Sorun yok' yaparsan izin verilir. |
| **Zombi cesedi yemeyi bitirdi** | `player`, `ragdoll` | SCP-049-2 bir cesedi yeyip iyileştikten hemen sonra olur. |
| **Zombi cesedi yemeyi bitirirken** | `healAmount`, `addToConsumedRagdollList`, `healIfAlreadyConsumed`, `player`, `ragdoll` | Yemek bittiğinde ve zombi iyileşmek üzereyken olur. Ne kadar iyileşeceğini değiştirebilirsin. Olayı iptal edersen gerçekleşmez. |

### Sunucu

| Olay | Verdikleri | Ne yapar |
|---|---|---|
| **Bağlantı denetlendi** | `userId`, `ipAddress`, `expiration`, `flags`, `region`, `signature`, `readerStartPosition` | Sunucu bağlanan kişiyi denetleyip içeri aldıktan sonra olur. *(gelişmiş)* |
| **Bağlantı denetlenirken** | `canJoin`, `userId`, `ipAddress`, `expiration`, `flags`, `region`, `signature`, `readerStartPosition`, `forceReject` | Sunucu bağlanan kişinin girip giremeyeceğine karar verirken, kişi henüz oyuncu değilken olur: yalnızca hesap kimliği ve adresi vardır. İptal edersen kişi geri çevrilir. *(gelişmiş)* |
| **Bir yasak değiştirildi** | `banType`, `banName`, `banId`, `banReason`, `banIssuer` | Mevcut bir yasak düzenlendikten hemen sonra olur. *(gelişmiş)* |
| **Bir yasak değiştirilirken** | `banType`, `banName`, `banId`, `banReason`, `banIssuer` | Listedeki mevcut bir yasak düzenlenmek üzereyken olur. Olayı iptal edersen gerçekleşmez. *(gelişmiş)* |
| **Bir yasak kaldırıldı** | `banType`, `banName`, `banId`, `banReason`, `banIssuer` | Bir yasak yasak listesinden çıkarıldıktan hemen sonra olur. *(gelişmiş)* |
| **Bir yasak kaldırılırken** | `banType`, `banName`, `banId`, `banReason`, `banIssuer` | Bir yasak yasak listesinden çıkarılmak üzereyken olur. Olayı iptal edersen gerçekleşmez. *(gelişmiş)* |
| **Bir yasak verildi** | `banType`, `banName`, `banId`, `banReason`, `banIssuer` | Bir yasak yasak listesine yazıldıktan hemen sonra olur. *(gelişmiş)* |
| **Bir yasak verilirken** | `banType`, `banName`, `banId`, `banReason`, `banIssuer` | Bir yasak, bir isim, kullanıcı kimliği ya da adres için yasak listesine yazılmak üzereyken olur. Yasağın türünü değiştirebilirsin. Olayı iptal edersen gerçekleşmez. *(gelişmiş)* |
| **Oyuncu atıldı** | `player`, `issuer`, `reason` | Bir oyuncu sunucudan atıldıktan hemen sonra olur. |
| **Oyuncu atılırken** | `player`, `issuer`, `reason` | Bir oyuncu sunucudan atılmadan hemen önce olur. Ona gösterilen sebebi değiştirebilirsin. Olayı iptal edersen gerçekleşmez. |
| **Oyuncu başka bir oyuncuyu bildirdi** | `player`, `target`, `reason` | Bir oyuncu sunucu yetkililerine bildirildikten hemen sonra olur. |
| **Oyuncu başka bir oyuncuyu bildirirken** | `player`, `target`, `reason` | Bir oyuncu başkasını sunucu yetkililerine bildirdiğinde olur. Hedef, bildirilen oyuncudur. Olayı iptal edersen gerçekleşmez. |
| **Oyuncu hile bildirdi** | `player`, `target`, `reason` | Hile bildirimi gönderildikten hemen sonra olur. Hedef, suçlanan kişidir. *(gelişmiş)* |
| **Oyuncu hile bildirirken** | `player`, `target`, `reason` | Bir oyuncu başkası hakkında merkezi rapor sistemine hile bildirimi gönderdiğinde olur. Hedef, suçlanan kişidir. Olayı iptal edersen gerçekleşmez. *(gelişmiş)* |
| **Oyuncu rozetini gösterdi ya da gizledi** | `player`, `isGlobalBadge`, `newVisibility` | Bir yetkili rütbe rozetini açıp kapattıktan hemen sonra olur. *(gelişmiş)* |
| **Oyuncu rozetini gösterip gizlerken** | `player`, `isGlobalBadge`, `newVisibility` | Bir yetkili rütbe rozetini açıp kapatırken olur. Olayı iptal edersen gerçekleşmez. *(gelişmiş)* |
| **Oyuncu satırı yetkili listesine eklendi** | `player`, `target` | Uzaktan yönetim listesi hazırlanırken her oyuncu için satırı eklendikten hemen sonra olur. *(gelişmiş)* |
| **Oyuncu satırı yetkili listesine eklenirken** | `player`, `target`, `prefix`, `inOverwatch`, `isMuted`, `body` | Uzaktan yönetim oyuncu listesi hazırlanırken her oyuncu için olur. O oyuncu için gösterilen ön eki ve yazıyı değiştirebilirsin. Olayı iptal edersen gerçekleşmez. *(gelişmiş)* |
| **Oyuncu susturuldu** | `player`, `issuer`, `isIntercom` | Bir oyuncu susturulduktan hemen sonra olur. Yalnızca interkomun susturulup susturulmadığını söyler. |
| **Oyuncu susturulurken** | `player`, `issuer`, `isIntercom` | Bir oyuncunun sesli sohbeti kapatılmadan hemen önce olur. 'issuer', işlemi uygulayan yetkilidir; 'isIntercom' yalnızca interkomun susturulup susturulmadığını söyler. Olayı iptal edersen gerçekleşmez. |
| **Oyuncu yasaklandı** | `player`, `playerId`, `issuer`, `reason`, `duration` | Bir oyuncu yasaklandıktan hemen sonra olur. Süre saniye cinsindendir. |
| **Oyuncu yasaklanırken** | `player`, `playerId`, `issuer`, `reason`, `duration` | Bir yetkili ya da script bir oyuncuyu yasakladığında olur. Sebebi ve süreyi (saniye) değiştirebilirsin. Olayı iptal edersen gerçekleşmez. |
| **Oyuncunun rütbesi değişirken** | `player`, `groupBadge` | Bir oyuncunun yetkili rütbesi ya da rozeti verilmeden ya da alınmadan hemen önce olur. Olayı iptal edersen gerçekleşmez. *(gelişmiş)* |
| **Oyuncunun rütbesi değişti** | `player`, `groupBadge` | Bir oyuncunun yetkili rütbesi ya da rozeti verildikten ya da alındıktan hemen sonra olur. *(gelişmiş)* |
| **Oyuncunun susturması kaldırıldı** | `player`, `issuer`, `isIntercom` | Bir oyuncunun susturması kaldırıldıktan hemen sonra olur. |
| **Oyuncunun susturması kaldırılırken** | `player`, `issuer`, `isIntercom` | Susturulmuş bir oyuncu sesli sohbetine kavuşmadan hemen önce olur. Olayı iptal edersen gerçekleşmez. |
| **Sunucu kapanıyor** |  | Sunucu kapanırken olur. Yalnızca hızlı işlere zaman kalır. |
| **Tüm eklentiler yüklendi** |  | Sunucu açılırken, tüm eklentiler yüklendiğinde bir kez olur. *(gelişmiş)* |
| **Yetkili bir oyuncunun bilgisine bakarken** | `player`, `target`, `isSensitiveInfo`, `hasSensitiveInfoPerms`, `hasUserIdPerms` | Bir yetkili uzaktan yönetim panelinde tek bir oyuncunun bilgisini açtığında olur. Hassas kısmı gösterip gizleyebilirsin. Olayı iptal edersen gerçekleşmez. *(gelişmiş)* |
| **Yetkili bir oyuncunun bilgisine baktı** | `player`, `target`, `isSensitiveInfo`, `hasUserIdPerms` | Bir yetkili uzaktan yönetim panelinde tek bir oyuncunun bilgisini aldıktan hemen sonra olur. *(gelişmiş)* |
| **Yetkili birkaç oyuncunun bilgisine bakarken** | `player`, `targets`, `isSensitiveInfo`, `hasSensitiveInfoPerms`, `hasUserIdPerms` | Bir yetkili uzaktan yönetim panelinde seçili birkaç oyuncunun bilgisini açtığında olur. Olayı iptal edersen gerçekleşmez. *(gelişmiş)* |
| **Yetkili birkaç oyuncunun bilgisine baktı** | `player`, `targets`, `isSensitiveInfo`, `hasUserIdPerms` | Bir yetkili uzaktan yönetim panelinde birkaç oyuncunun bilgisini aldıktan hemen sonra olur. *(gelişmiş)* |
| **Yetkili oyuncu hakkında ek bilgi istedi** | `player`, `selectedIdentifiers`, `isSensitiveInfo` | Bir yetkili uzaktan yönetim panelinden seçili oyuncular hakkında ek bilgi satırları istediğinde olur. *(gelişmiş)* |
| **Yetkili oyuncu listesini açarken** | `player`, `isDescending`, `sorting`, `viewHiddenLocalBadges`, `viewHiddenGlobalBadges` | Bir yetkili uzaktan yönetim panelinde oyuncu listesini açtığında olur. Sıralamayı ve gizli rozetlerin gösterilmesini değiştirebilirsin. Olayı iptal edersen gerçekleşmez. *(gelişmiş)* |
| **Yetkili oyuncu listesini açtı** | `player` | Bir yetkili uzaktan yönetim panelinde oyuncu listesini aldıktan hemen sonra olur. *(gelişmiş)* |
| **Yetkili sohbetine mesaj gönderildi** | `message`, `player` | Yetkili sohbetine bir mesaj gönderildikten hemen sonra olur. |
| **Yetkili sohbetine mesaj gönderilirken** | `message`, `player` | Bir yetkili yetkili sohbetine yazdığında olur. Mesajı değiştirebilirsin. Olayı iptal edersen gerçekleşmez. |

### Telefonlar ve ses kayıtları

| Olay | Verdikleri | Ne yapar |
|---|---|---|
| **Oyuncu ses kaydını çalmak üzereyken** | `player`, `position`, `seconds` | Oyuncu tesisteki ses kayıtlarından birinde tuşa bastığında, kayıt henüz çalmıyorsa çalışır. Engelleyebilirsin. |
| **Oyuncu telefonu kullanmak üzereyken** | `player`, `phone` | Oyuncu sabit telefonda tuşa bastığında, telefon aramadan, açılmadan ya da kapanmadan önce çalışır. Engelleyebilirsin. |
| **Telefon çalınca, bağlanınca ya da kapanınca** | `phone`, `state`, `before`, `player` | Bir sabit telefon bir durumdan ötekine her geçtiğinde çalışır. Tesisteki bütün telefonlar tek bir görüşmeyi paylaşır. |

### Klasik ZAMERT bileşenleri

| Olay | Verdikleri | Ne yapar |
|---|---|---|
| **Can Objesi hasar alınca** | `player`, `name`, `schematic`, `damage`, `health` | Onu kıran vuruş için de çalışır. Engellenen vuruşlar sayılmaz. |
| **Can Objesi kırılınca** | `player`, `name`, `schematic`, `damage`, `health` | Aynı vuruşun 'hasar aldı' olayından hemen sonra çalışır. |
| **Etkileşimli Obje kullanılınca** | `player`, `name`, `schematic` | Klasik bileşenin eylemleri yapıldıktan sonra çalışır. Oyuncu reddedildiyse, örneğin kartı yoksa, çalışmaz. |

### Mantık

| Olay | Verdikleri | Ne yapar |
|---|---|---|
| **Her birkaç saniyede bir** | `tick` | Proje durduğu sürece tekrar tekrar çalışır. |
| **Sinyal gelince** | `signal`, `player`, `value` | Sinyaller scriptlerin birbiriyle konuşmasını sağlar; schematic'ler ve paketler arasında da çalışır. |

## Fonksiyonlar

| Ad | Ne yapar |
|---|---|
| `abs(value)` | Eksi işaretini atar. |
| `all(list, rule)` | Hepsi kurala uyuyorsa evet. |
| `any(list, rule)` | En az biri kurala uyuyorsa evet. |
| `bar(value, max, length, full, empty)` | HUD için çubuk: bar(30, 100, 10) ███░░░░░░░ verir. |
| `best(list, rule)` | Sayısı en büyük olan. |
| `between(from, to, part)` | İki konum arasında bir nokta. 0 ilki, 1 ikincisi. |
| `cassieSeconds(text)` | Bir duyurunun söylenmesinin kaç saniye sürdüğü, örneğin cassieSeconds("BELL_START"). |
| `ceil(value)` | Yukarı yuvarlar. |
| `chance(percent)` | Verilen yüzdelik ihtimalle evet: chance(25). |
| `childOf(parent, name)` | Başka bir objenin içindeki bu adlı obje, yoksa hiçbir şey: childOf(kapı, "Kol"). |
| `clamp(value, min, max)` | Sayıyı iki sınır arasında tutar: clamp(değer, 0, 100). |
| `clock(seconds)` | Saniyeyi saat gibi yazar: clock(75) 1:15 verir. |
| `concat(values)` | Birkaç şeyi tek yazıda birleştirir. |
| `cos(degrees)` | Derece cinsinden açının kosinüsü. |
| `count(list)` | Listede kaç tane var. |
| `customRole(player)` | Oyuncunun şu an sahip olduğu özel rolün kimliği, yoksa boş: customRole(player). |
| `direction(from, to)` | Bir şeyden diğerine yön, bir metre uzunlukta. |
| `distance(a, b)` | İki şey arasındaki metre: oyuncu, obje, kapı, oda ya da konum. |
| `doorNamed(name)` | Adı bilinen kapı, örneğin doorNamed(Hcz096). Bu haritada yoksa boş. |
| `doorsIn(room)` | Bir odanın kapıları. |
| `doorsInZone(zone)` | Bir bölgenin bütün kapıları, örneğin doorsInZone(HeavyContainment). |
| `elevatorNamed(group)` | Bir gruptaki asansör, örneğin elevatorNamed(GateA01). Bu haritada yoksa boş. |
| `elevatorsInGroup(group)` | Bir gruptaki bütün asansörler. |
| `findObject(name)` | Bu scriptin schematic'i içindeki bu adlı obje, yoksa hiçbir şey. Yol da olur: findObject("Kapı/Kol"). |
| `findObjects(name)` | Bu scriptin schematic'i içindeki bu adlı bütün objeler. |
| `findPhone(name)` | Bu ada sahip sabit telefon ya da boş. |
| `findPlayer(text)` | Bir oyuncuyu id, kullanıcı id'si ya da adıyla bulur. Adın başı yeterli. Belli değilse hiç kimse. |
| `flatDistance(a, b)` | Yükseklik sayılmadan iki şey arasındaki metre. |
| `floor(value)` | Aşağı yuvarlar. |
| `generatorsIn(room)` | Bir odadaki jeneratörler. |
| `hue(degrees)` | Gökkuşağından renk: 0-360. Sayı zamanla değişirse renkler döner. |
| `inZone(player, id)` | Oyuncu yaşıyor ve bu kimlikli bölgenin içindeyse evet: inZone(player, "kasa"). |
| `isItem(item, id)` | Eşya, yerdeki eşya ya da yazı bu özel eşya ya da bu eşya tipiyse evet: isItem(eşya, "MedGun"). |
| `itemName(item)` | Eşyanın adı: varsa özel adı, yoksa tipinin okunaklı adı. Eşyalarda, yerdeki eşyalarda ve yazılarda çalışır. |
| `join(list, separator)` | Elemanları tek yazıda birleştirir: join(isimler, ", "). |
| `jsonText(text)` | Yazıyı web isteğindeki JSON'da tırnak içine konabilecek hale getirir: "{jsonText(player.Nickname)}". |
| `least(list, rule)` | Sayısı en küçük olan: least(everyone, x => distance(x, player)). |
| `lerp(from, to, part)` | İki sayı arasında bir nokta. 0 ilki, 1 ikincisi, 0.5 ortası. |
| `lockersIn(room)` | Bir odadaki dolaplar. |
| `lookAt(from, to)` | Bir şeyden diğerine bakan dönüş. |
| `loot(table)` | Ganimet tablosundan çeker ve çıkanların adlarını liste olarak verir. Boş çekimde ya da olmayan tabloda hiçbir şey çıkmaz. |
| `map(list, rule)` | Her birinden bir şey alır: map(everyone, x => x.Nickname). |
| `max(values)` | Sayıların en büyüğü. |
| `menuNumber(player, entry)` | Oyuncunun menü öğesindeki sayı: kaydırıcının değeri, listede seçimin sırası (0'dan başlar), anahtarda ilk seçenek için 1, ikincisi için 0. Oyuncu değiştirene kadar başlangıç değeri geçerlidir. |
| `menuText(player, entry)` | Oyuncunun menü öğesindeki yazı: yazılan metin ya da anahtar veya listede seçilen yazı. |
| `menuYes(player, entry)` | Anahtar ilk seçenekteyse, kaydırıcı sıfır değilse, liste ilk seçenekte değilse, yazı boş değilse ya da tuşa basılıysa evet. |
| `min(values)` | Sayıların en küçüğü. |
| `nearestDoor(position, metres)` | Bir konuma en yakın kapı. İkinci sayı metre olarak uzaklık sınırıdır, 0 sınır yok demek. |
| `nearestPhone(position)` | Bir yere en yakın sabit telefon ya da boş. |
| `nearestPlayer(position, among)` | Bir yere en yakın hayattaki oyuncu, yoksa hiç kimse. İkinci değer olarak bir liste verirsen sadece onların arasında arar. |
| `nextWaveSeconds(wave)` | Bu türden bir sonraki dalgaya kalan saniye: nextWaveSeconds("mtf"), "chaos", "miniMtf" ya da "miniChaos". Böyle bir dalga yoksa -1. |
| `npc(id)` | Bir NPC'yi kimliğiyle oyuncu olarak verir: npc("guide"). Yoksa boş. |
| `npcs()` | Şu an olan bütün NPC'ler, oyuncu listesi olarak. |
| `number(value)` | Bir şeyi sayıya çevirir. Sayı olmayan yazı 0 verir. |
| `pick(list)` | Listeden rastgele biri. |
| `pickMany(list, count)` | Rastgele, birbirinden farklı birkaçı. |
| `pickupsNear(position, metres)` | Verilen mesafedeki yerdeki eşyalar, en yakın olan önce. |
| `playersInRoom(room)` | Bir odadaki oyuncular. |
| `playersInsideZone(id)` | Bu kimlikli bölgenin içindeki yaşayan oyuncular: playersInsideZone("kasa"). |
| `playersInTeam(team)` | Bir takımdaki oyuncular: playersInTeam(Team.SCPs). |
| `playersInZone(zone)` | Tesisin bir bölgesindeki oyuncular. |
| `playersNear(position, metres)` | Bir yere verilen metreden daha yakın olan hayattaki oyuncular. |
| `playersWithCustomRole(id)` | Şu an bu özel role sahip herkes: playersWithCustomRole("medic"). |
| `playersWithRole(roleName)` | Belirli roldeki oyuncular: playersWithRole("ClassD") ya da özel bir rolün adı. |
| `point(id)` | Bu projenin bir noktasının bulunduğu yer. Noktalar Unity'de yapılır ve bağlı oldukları obje ya da odayla birlikte hareket eder. |
| `pointRotation(id)` | Bu projenin bir noktasının açısı, derece olarak. |
| `random(from, to)` | İkisinin arasında rastgele bir sayı. Tam sayı verirsen tam sayı gelir, iki uç da dahildir. |
| `randomAround(center, radius)` | Bir konumun çevresinde, aynı yükseklikte rastgele nokta. |
| `randomRoom(zone)` | Rastgele bir oda, bölge verirsen o bölgeden. Yoksa boş. |
| `range(from, to)` | Bir sayıdan diğerine tam sayılar. |
| `rgb(red, green, blue, alpha)` | Kırmızı, yeşil ve maviden renk, her biri 0-255. |
| `roomAt(position)` | Bir konumun içinde olduğu oda. Hiçbir odanın içinde değilse boş. |
| `roomNamed(name)` | İsmiyle bir oda, örneğin roomNamed(Hcz096). İsim birden çok varsa onlardan biri. Bu haritada yoksa boş. |
| `roomsInZone(zone)` | Bir bölgedeki bütün odalar, örneğin roomsInZone(LightContainment). |
| `roomsNamed(name)` | Bu isimdeki bütün odalar. |
| `round(value, decimals)` | En yakın tam sayı ya da verilen basamağa yuvarlar: round(1.26, 1). |
| `schematic(name)` | Oluşturulmuş bir schematic'in en üst objesi, yoksa hiçbir şey. |
| `shuffle(list)` | Aynı liste, karışık sırada. |
| `sin(degrees)` | Derece cinsinden açının sinüsü. |
| `sortBy(list, rule)` | Bir sayıya göre sıralı, en küçük önce. |
| `sqrt(value)` | Karekök. |
| `sum(list, rule)` | Her birinden bir sayı alıp toplar. |
| `teleportOn(id)` | Bu kimlikteki harita ışınlayıcısı varsa ve açıksa evet. |
| `teslasIn(room)` | Bir odadaki tesla kapıları. |
| `text(value)` | Her şeyi yazıya çevirir. |
| `vec(x, y, z)` | Üç sayıdan konum ya da yön. |
| `where(list, rule)` | Sadece kurala uyanlar: where(everyone, x => x.Health < 50). |
| `without(list, removed)` | Bazı elemanlar olmadan liste: without(everyone, [player]). |
| `workstationsIn(room)` | Bir odadaki silah tezgahları. |

## Hazır değerler

| Ad | Ne yapar |
|---|---|
| `time` | Sunucu açıldığından beri geçen saniye. Süre ölçmek için. |
| `hour` | Sunucudaki saat, 0-23. |
| `minute` | Sunucudaki dakika, 0-59. |
| `today` | Sunucudaki tarih, örneğin 2026-12-31. |
| `weekday` | Haftanın günü, 1 Pazartesi, 7 Pazar. |
| `allDoors` | Tesisteki bütün kapılar. |
| `allElevators` | Tesisteki bütün asansörler. |
| `inLobby` | Sunucu rauntun başlamasını beklerken evet. |
| `lobbyTime` | Lobi geri sayımında kalan saniye. Daha fazla oyuncu beklenirken -1, raunt başladıktan sonra 0. |
| `lobbyGuests` | Modunun lobisinde bulunan oyuncular. |
| `allTeslas` | Tesisteki bütün tesla kapıları. |
| `allGenerators` | Tesisteki bütün jeneratörler. |
| `allLockers` | Tesisteki bütün dolaplar. |
| `allWorkstations` | Tesisteki bütün silah tezgahları. |
| `thisNpc` | Bu scriptin ilgili olduğu NPC: olaydaki ya da scriptin yanında durduğu NPC. Başka yerde boştur. |
| `allPhones` | Tesisteki bütün sabit telefonlar. |
| `everyone` | Sunucudaki bütün oyuncular. NPC'ler ve sunucunun kendisi dahil değildir. |
| `alive` | Hayatta olan bütün oyuncular; SCP'ler ve Tutorial'lar dahil. |
| `spectators` | Ölmüş ve izleyici olan bütün oyuncular. |
| `humans` | Hayatta olan bütün insanlar: D sınıfı, bilim insanı, muhafız, MTF, Chaos ve Tutorial. SCP'ler insan sayılmaz. |
| `scps` | SCP olan bütün oyuncular. |
| `classD` | Bütün D sınıfı oyuncuları. |
| `scientists` | Bütün bilim insanları. |
| `guards` | Bütün tesis muhafızları. |
| `mtf` | Bütün Vakıf kuvvetleri (Nine-Tailed Fox); tesis muhafızları dahil değildir. |
| `chaos` | Bütün Chaos Insurgency oyuncuları. |
| `tutorials` | Tutorial rolündeki bütün oyuncular. |
| `playerCount` | Sunucuda kaç oyuncu var. NPC'ler sayılmaz. |
| `allRooms` | Tesisteki bütün odalar. |
| `roundTime` | Raunt başladığından beri geçen saniye. Oyuncular lobideyken 0. |
| `roundNumber` | Sunucu açıldığından beri oynanan raunt sayısı, şimdikiyle birlikte. |
| `warheadSeconds` | Alpha Warhead'in patlamasına kalan saniye. Geri sayım yoksa 0. |
