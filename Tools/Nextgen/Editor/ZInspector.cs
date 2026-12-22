using System;
using System.Linq;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;
using ZamertNext.Studio;

namespace ZamertNext.Editor
{
    [CustomEditor(typeof(ZamertComponent), true)]
    internal sealed class ZInspector : UnityEditor.Editor
    {
        private const string Roles = "enum:RoleTypeId";
        private readonly BoxBoundsHandle _box = new BoxBoundsHandle();
        private readonly SphereBoundsHandle _sphere = new SphereBoundsHandle();
        private ZForm _form;

        private ZamertComponent Component => (ZamertComponent)target;

        private bool InPackage
        {
            get
            {
                Transform root = ZProjectBuilder.RootOf(Component.transform);
                return root != null && ZProjectBuilder.IsPackage(root);
            }
        }

        private void OnEnable() => ZChecker.Renewed += Repaint;

        private void OnDisable() => ZChecker.Renewed -= Repaint;

        public override void OnInspectorGUI()
        {
            ZForm form = _form ?? (_form = new ZForm(Component));
            form.Begin();
            if (!(Component is ZamertMod) && ZProjectBuilder.RootOf(Component.transform) == null)
                EditorGUILayout.HelpBox(ZText.Pick("This object is not inside a schematic or a package, so it is not exported.", "Bu obje bir schematic'in ya da paketin içinde değil, bu yüzden aktarılmaz."), MessageType.Warning);
            form.Problems();
            if (Component.IsBroken)
            {
                ZBroken.Draw(Component);
                return;
            }

            switch (Component)
            {
                case ZamertMod mod: Mod(form, mod); break;
                case ZamertLogic logic: Logic(logic); break;
                case ZamertItem item: Item(form, item.Data); break;
                case ZamertRole role: Role(form, role.Data); break;
                case ZamertCommand command: Command(form, command.Data); break;
                case ZamertMenu menu: Menu(form, menu.Data); break;
                case ZamertZone zone: Zone(form, zone.Data); break;
                case ZamertPoint point: Point(form, point.Data); break;
                case ZamertHud hud: Hud(form, hud.Data); break;
                case ZamertRecipe recipe: Recipe(form, recipe.Data); break;
                case ZamertLoot loot: Loot(form, loot.Data); break;
                case ZamertNpc npc: Npc(form, npc.Data); break;
                case ZamertProject project: Project(form, project); break;
            }

            if (Component.OwnerKind != null)
                LogicButton();
            form.End();
        }

        private void Mod(ZForm form, ZamertMod component)
        {
            ZModDef mod = component.Data;
            form.Note("This scene is a mod: F7 packs its schematics, packages, maps and sounds into one .zmod file and sends it to the server. Anyone can put that file into LabAPI/configs/ZAMERT/Mods.|Bu sahne bir mod: F7 schematic'leri, paketleri, haritaları ve sesleri tek bir .zmod dosyasına koyup sunucuya gönderir. O dosyayı herkes LabAPI/configs/ZAMERT/Mods klasörüne koyabilir.");
            mod.Name = form.Text("Name|Ad", mod.Name, "What server owners read.|Sunucu sahiplerinin gördüğü ad.");
            mod.Id = form.Text("Id|Kimlik", mod.Id, "Names the file on the server. Letters, digits, - and _. Do not change it after sharing the mod.|Sunucudaki dosyanın adı. Harf, rakam, - ve _. Modu paylaştıktan sonra değiştirme.", true);
            mod.Version = form.Text("Version|Sürüm", mod.Version);
            mod.Author = form.Text("Made by|Yapan", mod.Author);
            mod.Description = form.Area("Description|Açıklama", mod.Description);

            form.Section("Where schematics appear|Schematic'ler nerede belirir");
            form.Note("A schematic placed in a MER map does not need this. Positions are measured from the room: type 'zamert where' in game to read them.|MER haritasına yerleştirilmiş schematic'in buna ihtiyacı yok. Konumlar odaya göre ölçülür: oyunda 'zamert where' yazıp oku.");
            string[] schematics = UnityEngine.Object.FindObjectsOfType<Schematic>().Select(x => x.name).OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToArray();
            form.List("In rooms|Odalarda", mod.Spawns, spawn =>
            {
                int at = Array.FindIndex(schematics, x => ZNames.Same(x, spawn.Schematic));
                string[] shown = at >= 0 || string.IsNullOrEmpty(spawn.Schematic) ? schematics : new[] { spawn.Schematic }.Concat(schematics).ToArray();
                int chosen = EditorGUILayout.Popup(ZForm.Say("Schematic|Schematic"), Math.Max(0, Array.FindIndex(shown, x => ZNames.Same(x, spawn.Schematic))), shown);
                if (chosen >= 0 && chosen < shown.Length)
                    spawn.Schematic = shown[chosen];
                form.Enum("Room|Oda", "RoomName", spawn.Room, x => spawn.Room = x);
                spawn.Position = form.Vector("Position in the room|Odadaki konum", spawn.Position);
                spawn.Rotation = form.Vector("Rotation|Dönüş", spawn.Rotation);
                spawn.Scale = form.Vector("Size|Boyut", spawn.Scale ?? new ZVec(1f, 1f, 1f));
                spawn.Chance = form.Number("Chance %|Olasılık %", spawn.Chance, "How likely it appears in a round.|Bir rauntta belirme olasılığı.", 0f, 100f);
            }, () => new ZModSpawnDef { Schematic = schematics.FirstOrDefault(), Room = "SzExterior" });
            foreach (ZModSpawnDef spawn in ZModExporter.GuideSpawns(schematics))
                GUILayout.Label("✔ " + spawn.Schematic + " > " + spawn.Room + ZText.Pick(" (stands under its room guide)", " (oda rehberinin altında)"), ZStyles.Small);

            form.List("MER maps loaded every round|Her raunt yüklenen MER haritaları", mod.Maps, map =>
            {
                map.Name = form.Text("Map|Harita", map.Name, "The name of a map you made with MER in game.|Oyunda MER ile yaptığın haritanın adı.", true);
                map.Chance = form.Number("Chance %|Olasılık %", map.Chance, null, 0f, 100f);
            }, () => new ZModMapDef());

            form.Section("Sounds|Sesler");
            serializedObject.Update();
            EditorGUILayout.PropertyField(serializedObject.FindProperty("sounds"), new GUIContent(ZForm.Say("Sounds (.ogg)|Sesler (.ogg)"),
                ZForm.Say("Audio files the blocks of this mod play.|Bu modun bloklarının çaldığı ses dosyaları.")), true);
            serializedObject.ApplyModifiedProperties();
        }

        private void LogicButton()
        {
            GUILayout.Space(6f);
            bool has = Component.TryGetComponent(out ZamertLogic _);
            if (GUILayout.Button(has ? ZText.Pick("Open its logic", "Mantığını aç") : ZText.Pick("Give it logic (blocks)", "Mantık ekle (bloklar)"), GUILayout.Height(26f)))
            {
                ZamertComponent component = Component;
                EditorApplication.delayCall += () => ZStudioWindow.Open(ZCreate.AddLogicFor(component));
            }
        }

        private void Logic(ZamertLogic logic)
        {
            if (GUILayout.Button(ZText.Pick("Open in the studio (F8)", "Stüdyoda aç (F8)"), GUILayout.Height(30f)))
                EditorApplication.delayCall += () => ZStudioWindow.Open(logic);
            string text = ZScriptEdit.ToReadable(logic.Data, ZCatalogStore.Catalog, reference => ZSceneNames.NameOf(logic, reference));
            GUILayout.Label(string.IsNullOrEmpty(text) ? ZText.Pick("Nothing happens yet.", "Henüz hiçbir şey yapmıyor.") : text, ZStyles.SmallWrap);
        }

        private string Id(ZForm form, string id, string help = "Name that blocks and commands use. Empty takes the name of the object.|Blokların ve komutların kullandığı ad. Boş bırakırsan objenin adı kullanılır.")
        {
            string typed = form.Text("Id|Kimlik", id, help);
            if (string.IsNullOrEmpty(typed))
                GUILayout.Label("> " + ZProjectBuilder.IdOf(Component, null), ZStyles.Small);
            return typed;
        }

        private void Item(ZForm form, ZItemDef item)
        {
            item.Id = Id(form, item.Id);
            item.Name = form.Text("Name|Ad", item.Name, "What players read. Empty takes the name of the object.|Oyuncuların gördüğü ad. Boş bırakırsan objenin adı kullanılır.");
            item.Description = form.Area("Description|Açıklama", item.Description);
            form.Enum("Looks like|Görünüşü", "ItemType", item.BaseItem, x => item.BaseItem = x, "The game item it is made of.|Hangi oyun eşyasından yapıldığı.");
            item.Scale = form.Size("Size|Boyut", item.Scale, "Size on the ground. 1 is normal.|Yerdeki boyutu. 1 normaldir.");
            item.GlowColor = form.Color("Glows on the ground|Yerde parlasın", item.GlowColor);

            form.Section("Messages|Mesajlar");
            item.HintOnPickup = form.Toggle("Show name when picked up|Alınca adını göster", item.HintOnPickup);
            item.HintOnEquip = form.Toggle("Show name when held|Eline alınca adını göster", item.HintOnEquip);
            item.HintSeconds = form.Number("Seconds on screen|Ekranda kalma süresi", item.HintSeconds);

            form.Section("Rules|Kurallar");
            item.BlockUse = form.Toggle("Only the blocks decide|Sadece bloklar karar versin", item.BlockUse, "Using the item does nothing on its own, only what its logic says.|Eşyayı kullanmak kendi başına bir şey yapmaz, sadece mantığında yazan olur.");
            item.Uses = form.Whole("Uses|Kullanım hakkı", item.Uses, "It disappears after this many uses. 0 means never.|Bu kadar kullanımdan sonra yok olur. 0 ise hiç bitmez.");
            item.UseCooldown = form.Number("Seconds between uses|Kullanımlar arası saniye", item.UseCooldown);
            item.DamageMultiplier = form.Number("Damage multiplier|Hasar çarpanı", item.DamageMultiplier, "2 doubles the damage, 0 removes it.|2 hasarı iki katına çıkarır, 0 sıfırlar.", 0f, 10000f);
            item.MagazineSize = form.Whole("Rounds in the magazine|Şarjördeki mermi", item.MagazineSize, "0 keeps the weapon's own value.|0 ise silahın kendi değeri kalır.", 0, 255);
            item.InfiniteAmmo = form.Toggle("Never runs out of ammo|Mermisi bitmesin", item.InfiniteAmmo);
            item.BlockDrop = form.Toggle("Cannot be dropped|Yere atılamasın", item.BlockDrop);
            item.Ignore914 = form.Toggle("SCP-914 leaves it alone|SCP-914 dokunmasın", item.Ignore914);
            item.RoundLimit = form.Whole("At most per round|Raunt başına en fazla", item.RoundLimit, "0 means no limit.|0 sınırsız demektir.");
            form.Names("Who may pick it up|Kim alabilir", Roles, item.AllowedRoles, "Empty means everyone.|Boş bırakırsan herkes alabilir.");

            form.List("Where it appears|Nerede çıkar", item.Spawns, x => Spawn(form, x, "room=In a room|Odada;zone=In a random room of a zone|Bir bölgenin rastgele odasında;point=At a point|Bir noktada;locker=In a locker|Dolapta;pickup=Instead of an item|Bir eşyanın yerine"),
                () => new ZSpawnDef { Target = "EzIntercom" }, "Leave empty when only blocks hand it out.|Sadece bloklarla veriyorsan boş bırak.");
        }

        private static void Spawn(ZForm form, ZSpawnDef spawn, string places)
        {
            string before = spawn.Where;
            spawn.Where = form.Choice("Place|Yer", spawn.Where, places);
            if (before != spawn.Where)
            {
                spawn.Target = null;
                spawn.Offset = null;
            }
            switch (spawn.Where)
            {
                case "room":
                    form.Enum("Room|Oda", "RoomName", spawn.Target, x => spawn.Target = x);
                    spawn.Offset = form.Vector("Position in the room|Odadaki konumu", spawn.Offset ?? new ZVec(0f, 1f, 0f), "Metres from the middle of the room, turned with the room.|Odanın ortasından metre cinsinden uzaklık, odayla birlikte döner.");
                    break;
                case "zone":
                    form.Enum("Zone|Bölge", "FacilityZone", spawn.Target, x => spawn.Target = x);
                    break;
                case "point":
                    form.Name("Point|Nokta", "point", spawn.Target, x => spawn.Target = x);
                    break;
                case "locker":
                    spawn.Target = form.Text("Locker|Dolap", spawn.Target, "Part of the locker's name. Empty means any locker.|Dolabın adının bir parçası. Boş bırakırsan herhangi biri olur.");
                    break;
                case "pickup":
                    form.Enum("Instead of|Şunun yerine", "ItemType", spawn.Target, x => spawn.Target = x);
                    break;
                case "role":
                    form.Enum("Where this role spawns|Şu rolün doğduğu yer", "RoleTypeId", spawn.Target, x => spawn.Target = x);
                    break;
            }

            spawn.Chance = form.Slider("Chance %|Şans %", spawn.Chance, 0f, 100f);
            spawn.Count = form.Whole("How many|Kaç tane", spawn.Count, null, 1, 200);
        }

        private void Role(ZForm form, ZRoleDef role)
        {
            role.Id = Id(form, role.Id);
            role.Name = form.Text("Name|Ad", role.Name, "What players read. Empty takes the name of the object.|Oyuncuların gördüğü ad. Boş bırakırsan objenin adı kullanılır.");
            role.Description = form.Area("Description|Açıklama", role.Description);
            form.Enum("Based on|Temel rol", "RoleTypeId", role.BaseRole, x => role.BaseRole = x, "Gives the looks, the voice and the team.|Görünüşü, sesi ve takımı belirler.");

            form.Section("Body|Vücut");
            role.Health = form.Number("Health|Can", role.Health, "0 keeps the health of the base role.|0 ise temel rolün canı kalır.");
            role.ArtificialHealth = form.Number("Artificial health|Yapay can", role.ArtificialHealth);
            role.HumeShield = form.Number("Hume shield|Hume kalkanı", role.HumeShield);
            role.Scale = form.Size("Size|Boyut", role.Scale);
            form.Template("Text under the name|Adın altındaki yazı", role.Info, x => role.Info = x, false, "Seen when looking at the player.|Oyuncuya bakınca görünür.");
            role.HideRoleName = form.Toggle("Hide the base role|Temel rolü gizle", role.HideRoleName, "Others read the custom name instead of the base role.|Diğerleri temel rol yerine özel adı görür.");
            role.DamageMultiplier = form.Number("Damage dealt multiplier|Verdiği hasar çarpanı", role.DamageMultiplier, "2 doubles what they do to others, 0 removes it.|2 verdiği hasarı iki katına çıkarır, 0 sıfırlar.");
            role.DamageTakenMultiplier = form.Number("Damage taken multiplier|Aldığı hasar çarpanı", role.DamageTakenMultiplier, "2 doubles what they suffer, 0 removes it.|2 aldığı hasarı iki katına çıkarır, 0 sıfırlar.");

            form.Section("Inventory|Envanter");
            role.KeepInventory = form.Toggle("Keep what they carry|Üzerindekiler kalsın", role.KeepInventory);
            if (!role.KeepInventory)
            {
                form.Names("Items|Eşyalar", "anyitem", role.Items);
                form.List("Ammo|Mermi", role.Ammo, x =>
                {
                    form.Enum("Kind|Tür", "ItemType", x.Ammo, v => x.Ammo = v);
                    x.Amount = form.Whole("Amount|Miktar", x.Amount, null, 0, 65535);
                }, () => new ZAmmoDef { Ammo = "Ammo9x19", Amount = 60 });
            }

            form.List("Effects|Etkiler", role.Effects, x =>
            {
                form.Name("Effect|Etki", "list:effects", x.Effect, v => x.Effect = v);
                x.Intensity = form.Whole("Strength|Güç", x.Intensity, null, 1, 255);
                x.Duration = form.Number("Seconds|Saniye", x.Duration, "0 lasts until death.|0 ölene kadar sürer.");
            }, () => new ZEffectDef { Effect = "MovementBoost", Intensity = 10 });

            form.Section("Who gets this role|Bu rolü kim alır");
            role.AutoAssign = form.Choice("On its own|Kendiliğinden", role.AutoAssign, "none=No, only with blocks or commands|Hayır, sadece blok ya da komutla;roundStart=At the start of the round|Raunt başında;wave=In respawn waves|Takviye dalgalarında");
            if (role.AutoAssign != "none")
            {
                form.Names("Players who are|Şu roldeki oyuncular", Roles, role.Replaces, "Empty uses the base role.|Boş bırakırsan temel rol kullanılır.");
                role.Chance = form.Slider("Chance %|Şans %", role.Chance, 0f, 100f);
                role.MinPlayers = form.Whole("From this many players|En az şu kadar oyuncu varsa", role.MinPlayers);
            }

            role.MaxAlive = form.Whole("At most alive at once|Aynı anda en fazla", role.MaxAlive, "0 means no limit.|0 sınırsız demektir.");

            role.KeepPosition = form.Toggle("Stay where they are|Olduğu yerde kalsın", role.KeepPosition);
            if (!role.KeepPosition)
                form.List("Where it spawns|Nerede doğar", role.Spawns, x => Spawn(form, x, "room=In a room|Odada;zone=In a random room of a zone|Bir bölgenin rastgele odasında;point=At a point|Bir noktada;role=Where another role spawns|Başka bir rolün doğduğu yerde"),
                    () => new ZSpawnDef { Target = "EzIntercom" }, "Empty uses the spawn of the base role.|Boş bırakırsan temel rolün doğma yeri kullanılır.");

            form.Section("Messages|Mesajlar");
            form.Template("Hint on spawn|Doğunca ipucu", role.SpawnHint, x => role.SpawnHint = x);
            form.Template("Broadcast on spawn|Doğunca duyuru", role.SpawnBroadcast, x => role.SpawnBroadcast = x);
            role.MessageSeconds = form.Number("Seconds on screen|Ekranda kalma süresi", role.MessageSeconds);
            role.SpawnCassie = form.Text("CASSIE on spawn|Doğunca CASSIE", role.SpawnCassie, "Words C.A.S.S.I.E. can speak, in English.|C.A.S.S.I.E.'nin söyleyebildiği İngilizce kelimeler.");
            role.DeathCassie = form.Text("CASSIE on death|Ölünce CASSIE", role.DeathCassie);

            form.Section("Rules|Kurallar");
            role.CanPickUpItems = form.Toggle("Can pick up items|Eşya alabilir", role.CanPickUpItems);
            role.CanDropItems = form.Toggle("Can drop items|Eşya atabilir", role.CanDropItems);
            role.CanUseDoors = form.Toggle("Can open doors|Kapı açabilir", role.CanUseDoors);
            role.CanTriggerTesla = form.Toggle("Triggers tesla gates|Tesla'yı tetikler", role.CanTriggerTesla);
            role.CanEscape = form.Toggle("Can escape|Kaçabilir", role.CanEscape);
            form.Names("Friendly teams|Dost takımlar", "enum:Team", role.FriendlyTeams, "They cannot hurt each other.|Birbirlerine hasar veremezler.");
        }

        private void Command(ZForm form, ZCommandDef command)
        {
            command.Name = form.Text("Command|Komut", command.Name, "One word. Empty takes the name of the object.|Tek kelime. Boş bırakırsan objenin adı kullanılır.");
            command.Id = Id(form, command.Id, "Name that blocks use for this command. Empty takes the command word.|Blokların bu komut için kullandığı ad. Boş bırakırsan komut kelimesi kullanılır.");
            command.Description = form.Text("Description|Açıklama", command.Description, "Shown in the help list.|Yardım listesinde görünür.");
            form.Names("Other names|Diğer adları", null, command.Aliases);

            form.Section("Where it works|Nerede çalışır");
            command.InPlayerConsole = form.Toggle("Player console (.name)|Oyuncu konsolu (.ad)", command.InPlayerConsole, "Players open it with the ~ key (ö on a Turkish keyboard) and type a dot before the name.|Oyuncular konsolu ö ya da ~ tuşuyla açar ve adın başına nokta koyar.");
            command.InRemoteAdmin = form.Toggle("Remote Admin|Remote Admin", command.InRemoteAdmin);
            command.InServerConsole = form.Toggle("Server console|Sunucu konsolu", command.InServerConsole);
            command.Permission = form.Text("Needed permission|Gereken yetki", command.Permission, "For example mymap.shop. Empty lets everyone use it.|Örneğin haritam.market. Boş bırakırsan herkes kullanır.");
            command.Cooldown = form.Number("Seconds between uses|Kullanımlar arası saniye", command.Cooldown);

            form.List("Inputs|Girdiler", command.Inputs, x =>
            {
                x.Name = form.Text("Name|Ad", x.Name, "The blocks read the typed value by this name.|Bloklar yazılan değeri bu adla okur.");
                x.Type = form.Choice("Kind|Tür", x.Type, "text=One word|Tek kelime;rest=The rest of the line|Satırın kalanı;number=Number|Sayı;bool=Yes or no|Evet ya da hayır;player=One player|Bir oyuncu;players=Several players|Birkaç oyuncu;item=Item|Eşya;role=Role|Rol");
                x.Optional = form.Toggle("May be left out|Yazılmayabilir", x.Optional);
                if (x.Optional)
                    x.Default = form.Text("Then use|O zaman şu kullanılsın", x.Default);
                x.Description = form.Text("Description|Açıklama", x.Description);
            }, () => new ZFieldDef { Name = ZScriptEdit.Unique(ZText.Pick("amount", "miktar"), name => command.Inputs.Any(x => ZNames.Same(x.Name, name))), Type = "number" },
                "What has to be typed after the name.|Addan sonra yazılması gerekenler.");
        }

        private void Menu(ZForm form, ZMenuDef menu)
        {
            menu.Id = Id(form, menu.Id);
            menu.Title = form.Text("Headline|Başlık", menu.Title, "Players find it in the game settings under Server-specific.|Oyuncular bunu oyun ayarlarında Server-specific sekmesinde bulur.");
            menu.Description = form.Text("Description|Açıklama", menu.Description);
            form.List("Entries|Öğeler", menu.Entries, x => Entry(form, x), () => NewEntry(menu));
        }

        private static ZMenuEntryDef NewEntry(ZMenuDef menu)
        {
            bool Taken(string label) => menu.Entries.Any(x => ZNames.Same(string.IsNullOrWhiteSpace(x.Id) ? ZIds.FromName(x.Label) : x.Id, ZIds.FromName(label)));
            return new ZMenuEntryDef { Label = ZScriptEdit.Unique(ZText.Pick("New entry", "Yeni öğe"), Taken), OptionA = ZText.Pick("On", "Açık"), OptionB = ZText.Pick("Off", "Kapalı") };
        }

        private static void Entry(ZForm form, ZMenuEntryDef entry)
        {
            entry.Kind = form.Choice("Kind|Tür", entry.Kind, "button=Button|Düğme;key=Key|Tuş;toggle=Two options|İki seçenek;slider=Slider|Kaydırıcı;dropdown=List|Liste;text=Text box|Yazı kutusu;label=Only text|Sadece yazı");
            entry.Label = form.Text("Label|Etiket", entry.Label);
            if (entry.Kind != "label")
            {
                entry.Id = form.Text("Id|Kimlik", entry.Id, "Name that blocks use. Empty takes the label.|Blokların kullandığı ad. Boş bırakırsan etiketten alınır.");
                if (string.IsNullOrEmpty(entry.Id))
                    GUILayout.Label("> " + ZIds.FromName(entry.Label), ZStyles.Small);
            }

            entry.Hint = form.Text("Help|Yardım", entry.Hint, "Shown when the mouse is over it.|Fare üzerine gelince görünür.");
            switch (entry.Kind)
            {
                case "button":
                    entry.ButtonText = form.Text("On the button|Düğmenin üstünde", entry.ButtonText, null, true);
                    entry.HoldSeconds = form.Number("Hold for seconds|Basılı tutma süresi", entry.HoldSeconds, "0 reacts to a click.|0 ise tıklama yeter.", 0f, 60f);
                    break;
                case "key":
                    form.Name("Suggested key|Önerilen tuş", "key", entry.Key, x => entry.Key = x ?? "None", "Players can change it. They have to set it once in their settings.|Oyuncular değiştirebilir. Ayarlarından bir kez kendileri atamalıdır.");
                    entry.AllowSpectators = form.Toggle("Also for spectators|İzleyiciler de kullansın", entry.AllowSpectators);
                    break;
                case "toggle":
                    entry.OptionA = form.Text("First option|Birinci seçenek", entry.OptionA, null, true);
                    entry.OptionB = form.Text("Second option|İkinci seçenek", entry.OptionB, null, true);
                    entry.DefaultB = form.Toggle("Start with the second|İkincisiyle başlasın", entry.DefaultB);
                    break;
                case "slider":
                    entry.Min = form.Number("Lowest|En az", entry.Min, null, -1000000f);
                    entry.Max = form.Number("Highest|En çok", entry.Max, null, -1000000f);
                    entry.Default = form.Number("Start value|Başlangıç", entry.Default, null, -1000000f);
                    entry.WholeNumbers = form.Toggle("Whole numbers|Tam sayı", entry.WholeNumbers);
                    break;
                case "dropdown":
                    form.Names("Options|Seçenekler", null, entry.Options);
                    entry.DefaultOption = form.Whole("Starts with number|Başlangıçtaki sıra", entry.DefaultOption + 1, null, 1, Mathf.Max(1, entry.Options.Count)) - 1;
                    break;
                case "text":
                    entry.Placeholder = form.Text("Shown while empty|Boşken görünen", entry.Placeholder);
                    entry.CharacterLimit = form.Whole("Most letters|En fazla harf", entry.CharacterLimit, null, 1, 1000);
                    break;
            }
        }

        private void Zone(ZForm form, ZZoneDef zone)
        {
            zone.Id = Id(form, zone.Id);
            zone.Shape = form.Choice("Shape|Şekil", zone.Shape, "box=Box|Kutu;sphere=Ball|Küre;cylinder=Cylinder|Silindir");
            zone.Center = form.Vector("Middle|Orta", zone.Center);
            ZVec size = form.Vector("Size|Boyut", zone.Size, "Drag the handles in the scene to change it.|Sahnedeki tutamaçları sürükleyerek değiştir.");
            zone.Size = new ZVec(Mathf.Max(0.01f, size.X), Mathf.Max(0.01f, size.Y), Mathf.Max(0.01f, size.Z));
            zone.Disabled = form.Toggle("Starts switched off|Kapalı başlasın", zone.Disabled);
            zone.Room = Room(form, zone.Room);
        }

        private void Point(ZForm form, ZPointDef point)
        {
            point.Id = Id(form, point.Id);
            form.Note("Place and turn the object like any other. The blue arrow is the direction players look.|Objeyi diğerleri gibi yerleştir ve döndür. Mavi ok oyuncuların baktığı yöndür.");
            point.Room = Room(form, point.Room);
        }

        private string Room(ZForm form, string room)
        {
            if (!InPackage)
                return null;
            form.Enum("Measured from room|Şu odaya göre", "RoomName", room, x => SetRoom(x), "The position of this object relative to the package is taken as metres from the middle of this room. Empty means the middle of the world.|Bu objenin pakete göre konumu, bu odanın ortasından metre olarak sayılır. Boşsa dünyanın ortasından.", true);
            return room;
        }

        private void SetRoom(string room)
        {
            switch (Component)
            {
                case ZamertZone zone: zone.Data.Room = room; break;
                case ZamertPoint point: point.Data.Room = room; break;
                case ZamertNpc npc:
                    npc.Data.Point = npc.Data.Point ?? new ZPointDef();
                    npc.Data.Point.Room = room;
                    break;
            }
        }

        private void Hud(ZForm form, ZHudDef hud)
        {
            hud.Id = Id(form, hud.Id);
            hud.Look = form.Choice("Look|Görünüm", hud.Look, "text=Plain text|Düz yazı;box=Box with a title|Başlıklı kutu;bar=Bar|Çubuk;table=Table|Tablo", "Boxes, bars and tables are drawn with the screen panels of SCP:SL 15.0. Players can turn those off in the game settings.|Kutu, çubuk ve tablo SCP:SL 15.0'ın ekran panelleriyle çizilir. Oyuncular bunları oyun ayarlarından kapatabilir.");
            bool table = ZNames.Same(hud.Look, "table");
            if (hud.IsPanel && !hud.IsBar)
                form.Template("Title|Başlık", hud.Title, x => hud.Title = x);
            form.Template("Text|Yazı", hud.Text, x => hud.Text = x, true, table
                ? "Every line is a row. Put a vertical line between the columns.|Her satır tablonun bir satırıdır. Sütunların arasına dikey çizgi koy."
                : "May contain values in curly brackets, for example {player.Nickname} or {money}.|Süslü parantez içinde değer olabilir, örneğin {player.Nickname} ya da {para}.");
            if (hud.IsBar)
                form.Formula("How full|Doluluk", hud.Value, x => hud.Value = x, "A number from 0 to 100, for example player.Health.|0 ile 100 arasında bir sayı, örneğin player.Health.");
            if (hud.IsPanel)
            {
                hud.Place = form.Choice("Place|Yer", hud.Place, "topleft=Top left|Sol üst;top=Top|Üst;topright=Top right|Sağ üst;left=Left|Sol;center=Middle|Orta;right=Right|Sağ;bottomleft=Bottom left|Sol alt;bottom=Bottom|Alt;bottomright=Bottom right|Sağ alt");
                hud.Width = form.Number("Width|Genişlik", hud.Width, "On a screen of 1920 by 1080.|1920'ye 1080 ekrana göre.", 60f, 1800f);
                hud.Color = form.Color("Colour|Renk", hud.Color);
                hud.Background = form.Color("Background|Arka plan", hud.Background);
            }
            else
            {
                hud.Height = form.Slider("Height on screen|Ekrandaki yüksekliği", hud.Height, 0f, 100f, "0 is the bottom, 100 the top.|0 en alt, 100 en üst.");
                hud.Align = form.Choice("Side|Taraf", hud.Align, "left=Left|Sol;center=Middle|Orta;right=Right|Sağ");
            }

            hud.Size = form.Whole("Letter size|Yazı boyutu", hud.Size, null, 4, 200);
            hud.AlwaysOn = form.Toggle("Everyone sees it|Herkes görsün", hud.AlwaysOn, "Otherwise a block shows and hides it.|Kapalıysa bir blok gösterip gizler.");
            form.Condition("Only when|Sadece şu durumda", hud.VisibleWhen, x => hud.VisibleWhen = x, "Checked for each player.|Her oyuncu için ayrı bakılır.");
        }

        private void Recipe(ZForm form, ZRecipeDef recipe)
        {
            recipe.Id = Id(form, recipe.Id);
            form.Name("Goes in|Giren", "anyitem", recipe.Input, x => recipe.Input = x);
            form.Enum("Setting|Ayar", "Scp914KnobSetting", recipe.Setting, x => recipe.Setting = x, "Empty means every setting.|Boşsa bütün ayarlarda geçerli.", true);
            form.List("Comes out (one of these)|Çıkan (bunlardan biri)", recipe.Outcomes, x =>
            {
                form.Name("Item|Eşya", "outcome", x.Item, v => x.Item = v, "The list also has \"destroys it\" (None) and \"leave it as it is\" (Same).|Listede \"yok et\" (None) ve \"aynı kalsın\" (Same) da var.");
                x.Weight = form.Number("Weight|Ağırlık", x.Weight, "2 comes out twice as often as 1.|2, 1'in iki katı sıklıkta çıkar.");
            }, () => new ZOutcomeDef { Item = "Medkit" });
        }

        private void Loot(ZForm form, ZLootDef loot)
        {
            loot.Id = Id(form, loot.Id);
            loot.Rolls = form.Whole("Draws|Çekiliş sayısı", loot.Rolls, "How many times something is drawn from the list.|Listeden kaç kez bir şey çekileceği.", 1, 100);
            form.List("Can contain|İçinden çıkabilenler", loot.Entries, x =>
            {
                form.Name("Item|Eşya", "lootitem", x.Item, v => x.Item = v, "The list also has \"nothing\" (None) for an empty draw.|Listede boş çekiliş için \"hiçbir şey\" (None) da var.");
                x.Min = form.Whole("From|En az", x.Min, null, 1, 100);
                x.Max = form.Whole("To|En çok", Mathf.Max(x.Min, x.Max), null, x.Min, 100);
                x.Weight = form.Number("Weight|Ağırlık", x.Weight, "2 comes out twice as often as 1.|2, 1'in iki katı sıklıkta çıkar.");
            }, () => new ZLootEntryDef { Item = "Medkit" });
        }

        private void Npc(ZForm form, ZNpcDef npc)
        {
            npc.Id = Id(form, npc.Id);
            npc.Name = form.Text("Name|Ad", npc.Name, "Shown above its head. Empty takes the name of the object.|Başının üstünde görünür. Boş bırakırsan objenin adı kullanılır.");
            form.Enum("Role|Rol", "RoleTypeId", npc.Role, x => npc.Role = x);
            form.Name("Custom role|Özel rol", "customrole", npc.CustomRole, x => npc.CustomRole = x, "Optional.|İsteğe bağlı.");
            npc.Info = form.Text("Text under the name|Adın altındaki yazı", npc.Info);
            npc.Scale = form.Size("Size|Boyut", npc.Scale);
            npc.GodMode = form.Toggle("Cannot be hurt|Hasar almasın", npc.GodMode);
            if (!npc.GodMode)
                npc.RespawnSeconds = form.Number("Comes back after seconds|Kaç saniye sonra geri gelsin", npc.RespawnSeconds, "0 means it stays dead.|0 ise ölü kalır.");
            npc.Health = form.Number("Health|Can", npc.Health, "0 keeps the health of the role.|0 ise rolün canı kalır.");
            form.Names("Items|Eşyalar", "anyitem", npc.Items, "It holds the first one.|İlkini elinde tutar.");
            npc.SpawnOnStart = form.Toggle("There from the start|Baştan beri orada", npc.SpawnOnStart, "Otherwise a block makes it appear.|Kapalıysa bir blok ortaya çıkarır.");
            npc.LookRange = form.Number("Looks at players within metres|Şu kadar metredeki oyuncuya baksın", npc.LookRange, "0 turns it off.|0 kapatır.", 0f, 100f);
            npc.TalkRange = form.Number("Can be used within metres|Şu kadar metreden kullanılabilsin", npc.TalkRange, "Players press E on it. 0 turns it off.|Oyuncular üzerinde E'ye basar. 0 kapatır.", 0f, 20f);
            form.Names("Walks between points|Şu noktalar arasında yürüsün", "point", npc.Patrol);
            if (npc.Patrol.Count > 0)
                npc.PatrolWait = form.Number("Waits at each point|Her noktada bekleme", npc.PatrolWait, "Seconds.|Saniye.");
            else
                npc.Wander = form.Toggle("Wanders around on its own|Kendi başına gezsin", npc.Wander, "Finds its way to random places, opening doors on the way.|Rastgele yerlere kendi yolunu bulup gider, yoldaki kapıları açar.");
            if (npc.Wander && npc.Patrol.Count == 0)
                npc.WanderRadius = form.Number("Stays within metres|Şu kadar metre içinde kalsın", npc.WanderRadius, "0 means its whole zone.|0 ise bütün bölüm.", 0f, 500f);
            npc.OpensDoors = form.Choice("Opens doors on its way|Yolundaki kapıları açsın", npc.OpensDoors, "normal=Doors without a keycard|Kart istemeyenleri;all=All doors|Bütün kapıları;none=None|Hiçbirini");
            if (InPackage)
                Room(form, npc.Point?.Room);
        }

        private void Project(ZForm form, ZamertProject project)
        {
            ZBundle bundle = project.Data;
            bool package = project is ZamertPackage;
            Transform root = ZProjectBuilder.RootOf(project.transform);
            if (root != null && root != project.transform)
            {
                EditorGUILayout.HelpBox(ZText.Pick(ZText.F("This component is ignored: shared variables and settings only count on '{0}' itself.", root.name),
                    ZText.FTr("Bu bileşen yok sayılıyor: paylaşılan değişkenler ve ayarlar sadece '{0}' objesinin kendisinde geçerli.", root.name)), MessageType.Error);
            }

            form.Note(package
                ? "Everything below this object runs on the whole server, without a schematic. Export sends it to the server as one file.|Bu objenin altındaki her şey schematic olmadan bütün sunucuda çalışır. Aktarınca sunucuya tek dosya olarak gider."
                : "Shared by all logic of this schematic.|Bu schematic'in bütün mantıkları bunları paylaşır.");
            bundle.Author = form.Text("Made by|Yapan", bundle.Author);
            bundle.Version = form.Text("Version|Sürüm", bundle.Version);
            bundle.Description = form.Area("Description|Açıklama", bundle.Description);

            form.List("Settings for server owners|Sunucu sahibi ayarları", bundle.Settings, x =>
            {
                x.Name = form.Text("Name|Ad", x.Name, "Use it in blocks like a variable.|Bloklarda değişken gibi kullan.");
                x.Type = form.Choice("Kind|Tür", x.Type, "text=Text|Yazı;number=Number|Sayı;bool=Yes or no|Evet ya da hayır");
                x.Default = form.Text("Start value|Başlangıç", x.Default);
                x.Description = form.Text("Description|Açıklama", x.Description);
            }, () => new ZSettingDef
            {
                Name = ZScriptEdit.Unique(ZText.Pick("setting", "ayar"), name => bundle.Settings.Any(x => ZNames.Same(x.Name, name)) || bundle.Variables.Any(x => ZNames.Same(x.Name, name))),
                Type = "number", Default = "1",
            }, "They are written to a file on the server, so they can be changed without Unity.|Sunucuda bir dosyaya yazılır, Unity olmadan değiştirilebilir.");

            GUILayout.Label(bundle.Variables.Count + ZText.Pick(" shared variables. Edit them in the studio.", " paylaşılan değişken. Stüdyoda düzenle."), ZStyles.Small);
            if (GUILayout.Button(ZText.Pick("Open the studio", "Stüdyoyu aç")))
                EditorApplication.delayCall += () => ZStudioWindow.Open(root == null ? null : ZProjectBuilder.ComponentsOf<ZamertLogic>(root).FirstOrDefault());
        }

        private void OnSceneGUI()
        {
            if (!(Component is ZamertZone zone) || zone.IsBroken)
                return;

            ZZoneDef data = zone.Data;
            Vector3 center = ZProjectBuilder.ToVector(data.Center);
            Vector3 size = ZProjectBuilder.ToVector(data.Size);
            using (new Handles.DrawingScope(ZGizmos.ZoneColor, zone.transform.localToWorldMatrix))
            {
                EditorGUI.BeginChangeCheck();
                switch (data.Shape)
                {
                    case "sphere":
                        _sphere.center = center;
                        _sphere.radius = size.x / 2f;
                        _sphere.DrawHandle();
                        center = _sphere.center;
                        size = Vector3.one * (_sphere.radius * 2f);
                        break;
                    case "cylinder":
                        _box.center = center;
                        _box.size = new Vector3(size.x, size.y, size.x);
                        _box.DrawHandle();
                        center = _box.center;
                        float diameter = Mathf.Abs(_box.size.x - size.x) > 1e-4f ? _box.size.x : _box.size.z;
                        size = new Vector3(diameter, _box.size.y, diameter);
                        break;
                    default:
                        _box.center = center;
                        _box.size = size;
                        _box.DrawHandle();
                        center = _box.center;
                        size = _box.size;
                        break;
                }

                if (!EditorGUI.EndChangeCheck())
                    return;
            }

            Undo.RecordObject(zone, "ZAMERT " + zone.name);
            data.Center = ZProjectBuilder.Vector(center);
            data.Size = ZProjectBuilder.Vector(Vector3.Max(size, Vector3.one * 0.01f));
            zone.Save();
            EditorUtility.SetDirty(zone);
            ZChecker.Touch();
        }
    }

    internal static class ZGizmos
    {
        public static readonly Color ZoneColor = new Color(0.2f, 0.85f, 0.6f, 1f);
        private static readonly Color PointColor = new Color(0.35f, 0.65f, 1f, 1f);
        private static readonly Color NpcColor = new Color(1f, 0.75f, 0.3f, 1f);

        private static void Name(Vector3 position, ZamertComponent component, string id)
        {
            if (Camera.current != null && (Camera.current.transform.position - position).sqrMagnitude < 900f)
                Handles.Label(position, ZProjectBuilder.IdOf(component, id), EditorStyles.whiteMiniLabel);
        }

        [DrawGizmo(GizmoType.NonSelected | GizmoType.Selected | GizmoType.Pickable)]
        private static void Draw(ZamertZone zone, GizmoType type)
        {
            ZZoneDef data = zone.Data;
            Vector3 center = ZProjectBuilder.ToVector(data.Center);
            Vector3 size = ZProjectBuilder.ToVector(data.Size);
            Color fill = data.Disabled ? Color.gray : ZoneColor;
            fill.a = (type & GizmoType.Selected) != 0 ? 0.22f : 0.1f;
            Gizmos.matrix = zone.transform.localToWorldMatrix;
            Gizmos.color = fill;
            if (data.Shape == "sphere")
            {
                Gizmos.DrawSphere(center, size.x / 2f);
            }
            else if (data.Shape == "cylinder")
            {
                Mesh cylinder = Cylinder;
                if (cylinder != null)
                    Gizmos.DrawMesh(cylinder, center, Quaternion.identity, new Vector3(size.x, size.y / 2f, size.x));
            }
            else
            {
                Gizmos.DrawCube(center, size);
                Gizmos.color = new Color(fill.r, fill.g, fill.b, 0.7f);
                Gizmos.DrawWireCube(center, size);
            }

            Gizmos.matrix = Matrix4x4.identity;
            Name(zone.transform.TransformPoint(center), zone, data.Id);
        }

        private static Mesh _cylinder;

        private static Mesh Cylinder => _cylinder != null ? _cylinder : _cylinder = Resources.GetBuiltinResource<Mesh>("Cylinder.fbx");

        [DrawGizmo(GizmoType.NonSelected | GizmoType.Selected | GizmoType.Pickable)]
        private static void Draw(ZamertPoint point, GizmoType type)
        {
            Transform transform = point.transform;
            Gizmos.color = PointColor;
            Gizmos.DrawSphere(transform.position, 0.12f);
            Gizmos.DrawLine(transform.position, transform.position + transform.forward * 0.8f);
            Gizmos.DrawLine(transform.position, transform.position + Vector3.up * 1.8f);
            Name(transform.position + Vector3.up * 2f, point, point.Data.Id);
        }

        [DrawGizmo(GizmoType.NonSelected | GizmoType.Selected | GizmoType.Pickable)]
        private static void Draw(ZamertNpc npc, GizmoType type)
        {
            Vector3 scale = npc.Data.Scale == null ? Vector3.one : ZProjectBuilder.ToVector(npc.Data.Scale);
            Vector3 feet = npc.transform.position;
            Gizmos.color = NpcColor;
            Gizmos.DrawWireSphere(feet + Vector3.up * 1.65f * scale.y, 0.2f * scale.x);
            Gizmos.DrawWireCube(feet + Vector3.up * 0.75f * scale.y, new Vector3(0.5f * scale.x, 1.45f * scale.y, 0.3f * scale.z));
            Gizmos.DrawLine(feet + Vector3.up * 1.2f * scale.y, feet + Vector3.up * 1.2f * scale.y + npc.transform.forward);
            Name(feet + Vector3.up * 2.1f * scale.y, npc, npc.Data.Id);

            Transform root = (type & GizmoType.Selected) != 0 ? ZProjectBuilder.RootOf(npc.transform) : null;
            if (root == null)
                return;
            ZamertPoint[] points = ZProjectBuilder.ComponentsOf<ZamertPoint>(root).ToArray();
            Vector3 from = feet;
            foreach (string id in npc.Data.Patrol)
            {
                ZamertPoint next = points.FirstOrDefault(x => ZNames.Same(ZProjectBuilder.IdOf(x, x.Data.Id), id));
                if (next == null)
                    continue;
                Gizmos.DrawLine(from, next.transform.position);
                from = next.transform.position;
            }
        }
    }
}
