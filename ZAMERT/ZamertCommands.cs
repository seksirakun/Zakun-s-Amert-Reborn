using CommandSystem;
using LabApi.Features.Permissions;
using LabApi.Features.Wrappers;
using PlayerRoles.FirstPersonControl;
using RemoteAdmin;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using ZamertNext;
using ZamertNext.Features;

namespace ZAMERT
{
    [CommandHandler(typeof(RemoteAdminCommandHandler))]
    [CommandHandler(typeof(GameConsoleCommandHandler))]
    public class ZamertCommand : ICommand
    {
        private const int MaxAnswer = 1800;

        private sealed class Call
        {
            public Player Player;
            public List<string> Words;
            public string Typed;
            public readonly StringBuilder Text = new StringBuilder();

            public void Line(string text)
            {
                if (Text.Length > 0)
                    Text.Append('\n');
                Text.Append(text);
            }
        }

        private sealed class Sub
        {
            public string Name;
            public string Usage;
            public string HelpEn;
            public string HelpTr;

            public Func<List<string>, bool> Changes;

            public bool NeedsNextgen;
            public Func<Call, bool> Run;
        }

        private static readonly Func<List<string>, bool> Always = words => true;

        private static readonly List<Sub> Subs = new List<Sub>
        {
            new Sub { Name = "help", HelpEn = "Lists what this command can do.", HelpTr = "Bu komutun neler yapabildiğini listeler.", Run = Help },
            new Sub { Name = "status", HelpEn = "Version, packages, schematics with logic and running scripts.", HelpTr = "Sürüm, paketler, mantığı olan schematic'ler ve çalışan scriptler.", Run = Status },
            new Sub { Name = "packages", HelpEn = "Lists the packages and whether they run.", HelpTr = "Paketleri ve çalışıp çalışmadıklarını listeler.", NeedsNextgen = true, Run = Packages },
            new Sub { Name = "reload", Usage = "[name]", Changes = Always, HelpEn = "Loads a package or schematic logic again. Without a name it loads all of them again.", HelpTr = "Bir paketi ya da schematic mantığını yeniden yükler. İsim vermezsen hepsini yeniden yükler.", NeedsNextgen = true, Run = Reload },
            new Sub { Name = "errors", Usage = "[clear]", Changes = words => Is(words, "clear"), HelpEn = "Shows the latest problems of the maps. 'clear' forgets them.", HelpTr = "Haritaların son sorunlarını gösterir. 'clear' hepsini unutturur.", NeedsNextgen = true, Run = Errors },
            new Sub { Name = "trace", Usage = "on|off", Changes = words => Is(words, "on") || Is(words, "off"), HelpEn = "Writes every block that runs to the console. Turn it off again afterwards.", HelpTr = "Çalışan her bloğu konsola yazar. İşin bitince tekrar kapat.", NeedsNextgen = true, Run = Trace },
            new Sub { Name = "vars", Usage = "[project]", HelpEn = "Shows the values of the variables of a project, or of all.", HelpTr = "Bir projenin ya da hepsinin değişken değerlerini gösterir.", NeedsNextgen = true, Run = Variables },
            new Sub { Name = "signal", Usage = "<name> [player]", Changes = Always, HelpEn = "Sends a signal, as the block 'Send a signal' does.", HelpTr = "'Sinyal gönder' bloğu gibi bir sinyal gönderir.", NeedsNextgen = true, Run = Signal },
            new Sub { Name = "give", Usage = "<player> <item>", Changes = Always, HelpEn = "Gives an item or custom item to players.", HelpTr = "Oyunculara bir eşya ya da özel eşya verir.", NeedsNextgen = true, Run = Give },
            new Sub { Name = "role", Usage = "<player> <role>", Changes = Always, HelpEn = "Turns players into a role or custom role.", HelpTr = "Oyuncuları bir role ya da özel role çevirir.", NeedsNextgen = true, Run = Role },
            new Sub { Name = "items", HelpEn = "Lists the custom items.", HelpTr = "Özel eşyaları listeler.", NeedsNextgen = true, Run = Items },
            new Sub { Name = "roles", HelpEn = "Lists the custom roles.", HelpTr = "Özel rolleri listeler.", NeedsNextgen = true, Run = Roles },
            new Sub { Name = "mods", HelpEn = "Lists the mods and whether they run.", HelpTr = "Modları ve çalışıp çalışmadıklarını listeler.", NeedsNextgen = true, Run = Mods },
            new Sub { Name = "mod", Usage = "info|enable|disable|reload <id>", Changes = words => Is(words, "enable") || Is(words, "disable") || Is(words, "reload"), HelpEn = "Shows one mod, or turns it on or off, or reads it again.", HelpTr = "Bir modu gösterir, açar, kapatır ya da yeniden okur.", NeedsNextgen = true, Run = Mod },
            new Sub { Name = "where", HelpEn = "Shows the room you are in and your place in it, for placing things in mods.", HelpTr = "Modda bir şey yerleştirmek için bulunduğun odayı ve odadaki yerini gösterir.", Run = Where },
            new Sub { Name = "guide", Usage = "[room|all]", Changes = Always, HelpEn = "Writes the shape of a room for the Unity tools, to build schematics right where they appear.", HelpTr = "Bir odanın şeklini Unity araçları için yazar; schematic'ler tam belirecekleri yerde yapılır.", NeedsNextgen = true, Run = Guide },
            new Sub { Name = "catalog", HelpEn = "Shows where the block catalog for Unity is.", HelpTr = "Unity için blok kataloğunun nerede olduğunu gösterir.", NeedsNextgen = true, Run = Catalog },
            new Sub { Name = "data", Usage = "delete <project> [userId]", Changes = words => Is(words, "delete"), HelpEn = "Deletes saved variables of a project, or only those of one player (user id or name).", HelpTr = "Bir projenin kayıtlı değişkenlerini ya da sadece bir oyuncununkini (kimlik ya da ad) siler.", NeedsNextgen = true, Run = Data },
            new Sub { Name = "prefabs", Usage = "[filter]", HelpEn = "Writes the names of all network prefabs to a file.", HelpTr = "Bütün ağ prefab adlarını bir dosyaya yazar.", Run = Prefabs },
            new Sub { Name = "audio", Changes = Always, HelpEn = "Forgets the loaded audio files, so they load again.", HelpTr = "Yüklenmiş ses dosyalarını unutur, tekrar yüklenirler.", Run = Audio },
        };

        private static bool Is(List<string> words, string first) => words.Count > 0 && ZNames.Same(words[0], first);

        public string Command { get { return "zamert"; } }
        public string[] Aliases { get { return new[] { "zm" }; } }
        public string Description { get { return "ZAMERT: status, mods, packages, reload, errors, give, role, where ... (zamert help)"; } }

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            if (ZAMERTPlugin.Singleton == null)
            {
                response = "ZAMERT is not loaded.";
                return false;
            }

            try
            {
                return Run(arguments, sender, out response);
            }
            catch (Exception error)
            {
                ZLog.Warn("zamert: " + error);
                response = ZText.Pick("Something went wrong: ", "Bir şey ters gitti: ") + error.Message;
                return false;
            }
        }

        private static bool Run(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            string typed = arguments.Array == null ? string.Empty : string.Join(" ", arguments.Array, arguments.Offset, arguments.Count);
            List<string> words = ZCommandInputs.Split(typed).Select(x => x.Value).ToList();
            string name = words.Count == 0 ? "status" : words[0].ToLowerInvariant();
            Sub sub = Subs.FirstOrDefault(x => x.Name == name);
            if (sub == null)
            {
                string close = ZNames.Closest(name, Subs.Select(x => x.Name));
                response = ZText.Pick(ZText.F("There is no sub-command '{0}'.{1} Type: zamert help", name, close == null ? string.Empty : ZText.F(" Did you mean '{0}'?", close)),
                    ZText.FTr("'{0}' diye bir alt komut yok.{1} Yaz: zamert help", name, close == null ? string.Empty : ZText.FTr(" '{0}' mı demek istedin?", close)));
                return false;
            }

            Player player = null;
            if (sender is PlayerCommandSender playerSender)
            {
                player = Player.Get(playerSender.ReferenceHub);
                if (player == null || player.IsDestroyed)
                {
                    response = ZText.Pick("This command is not available right now.", "Bu komut şu an kullanılamıyor.");
                    return false;
                }

                if (sub.Changes != null && sub.Changes(words.Skip(1).ToList()) && !player.HasAnyPermission("zamert." + sub.Name, "zamert.*"))
                {
                    response = ZText.Pick(ZText.F("You need the permission zamert.{0} (or zamert.*) for this.", sub.Name),
                        ZText.FTr("Bunun için zamert.{0} (ya da zamert.*) iznine ihtiyacın var.", sub.Name));
                    return false;
                }
            }

            if (sub.NeedsNextgen && !ZNextgen.Active)
            {
                response = ZText.Pick("ZAMERT Nextgen is switched off in the config.", "ZAMERT Nextgen ayarlardan kapatılmış.");
                return false;
            }

            Call call = new Call { Player = player, Words = words.Skip(1).ToList(), Typed = words.Count > 1 ? typed.Substring(ZCommandInputs.Split(typed)[1].Key) : string.Empty };
            bool ok = sub.Run(call);
            string text = call.Text.ToString();
            response = text.Length > MaxAnswer ? text.Substring(0, MaxAnswer) + "…" : text;
            return ok;
        }

        private static bool Help(Call call)
        {
            call.Line(ZText.Pick("ZAMERT commands (zamert <sub-command>):", "ZAMERT komutları (zamert <alt komut>):"));
            foreach (Sub sub in Subs)
                call.Line("  " + sub.Name + (sub.Usage == null ? string.Empty : " " + sub.Usage) + " - " + ZText.Pick(sub.HelpEn, sub.HelpTr));
            call.Line(ZText.Pick("Anything that changes something needs the permission zamert.<sub-command> or zamert.*.", "Bir şeyi değiştiren her komut için zamert.<alt komut> ya da zamert.* izni gerekir."));
            return true;
        }

        private static bool Status(Call call)
        {
            ZAMERTPlugin plugin = ZAMERTPlugin.Singleton;
            StringBuilder builder = new StringBuilder();
            builder.Append("ZAMERT ").Append(plugin.Version);
            builder.Append(" | ").Append(ZText.Pick("schematics ", "schematic ")).Append(plugin.CodeClassPair != null ? plugin.CodeClassPair.Count : 0);
            builder.Append(" | ").Append(ZText.Pick("round vars ", "raunt değişkeni ")).Append(plugin.RoundVariable != null ? plugin.RoundVariable.Count : 0);

            Dictionary<string, int> counts = new Dictionary<string, int>();
            foreach (ZAMERTInteractable item in RegistryMaintenance.All())
            {
                string name = item.GetType().Name;
                int count;
                counts.TryGetValue(name, out count);
                counts[name] = count + 1;
            }

            if (counts.Count == 0)
            {
                builder.Append(" | ").Append(ZText.Pick("no live objects", "canlı obje yok"));
            }
            else
            {
                builder.Append(" | ");
                builder.Append(string.Join(", ", counts.OrderBy(pair => pair.Key).Select(pair => pair.Key + "=" + pair.Value).ToArray()));
            }

            call.Line(builder.ToString());
            if (!ZNextgen.Active)
            {
                call.Line(ZText.Pick("Nextgen: switched off in the config.", "Nextgen: ayarlardan kapalı."));
                return true;
            }

            List<ZProject> packages = ZNextgen.Projects.Where(x => x.IsPackage).ToList();
            List<ZProject> schematics = ZNextgen.Projects.Where(x => !x.IsPackage).ToList();
            int scripts = ZNextgen.Projects.Sum(x => x.Scripts.Count);
            int events = ZNextgen.Projects.Sum(x => x.Scripts.Sum(s => s.Triggers.Count));
            call.Line(ZText.Pick(
                ZText.F("Nextgen: {0} packages, {1} schematics with logic, {2} scripts with {3} events, {4} runs waiting, {5} problems.", packages.Count, schematics.Count, scripts, events, ZScheduler.Count, ZLog.Recent.Count),
                ZText.FTr("Nextgen: {0} paket, mantığı olan {1} schematic, {2} olaylı {3} script, {4} bekleyen çalışma, {5} sorun.", packages.Count, schematics.Count, events, scripts, ZScheduler.Count, ZLog.Recent.Count)));
            foreach (ZProject project in schematics.Take(10))
                call.Line("  " + project.Name + " - " + project.Scripts.Count + ZText.Pick(" scripts", " script"));
            if (schematics.Count > 10)
                call.Line("  … " + (schematics.Count - 10));
            return true;
        }

        private static bool Packages(Call call)
        {
            List<ZProject> packages = ZNextgen.Projects.Where(x => x.IsPackage).ToList();
            string folder = ZPaths.Packages;
            call.Line(ZText.Pick(ZText.F("Packages in {0}:", folder), ZText.FTr("{0} içindeki paketler:", folder)));
            foreach (ZProject project in packages)
            {
                string version = string.IsNullOrEmpty(project.Bundle.Version) ? string.Empty : " v" + project.Bundle.Version;
                int problems = project.Program.Diagnostics.Items.Count(x => x.Severity == ZSeverity.Error);
                int events = project.Scripts.Sum(x => x.Triggers.Count);
                call.Line("  " + project.Name + version + " - " + ZText.Pick(ZText.F("running, {0} scripts, {1} events", project.Scripts.Count, events),
                    ZText.FTr("çalışıyor, {0} script, {1} olay", project.Scripts.Count, events))
                    + (problems > 0 ? ZText.Pick(ZText.F(", {0} errors", problems), ZText.FTr(", {0} hata", problems)) : string.Empty));
            }

            foreach (string file in Directory.Exists(folder) ? Directory.GetFiles(folder, "*.json").OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToArray() : new string[0])
            {
                string name = Path.GetFileNameWithoutExtension(file);
                if (!packages.Any(x => string.Equals(x.SourceFile, file, StringComparison.OrdinalIgnoreCase)))
                    call.Line("  " + name + " - " + (ZNextgen.Settings.DisabledPackages.Any(x => ZNames.Same(x, name)) ? ZText.Pick("switched off in the config", "ayarlardan kapalı") : ZText.Pick("not running (see the server console)", "çalışmıyor (sunucu konsoluna bak)")));
            }

            if (packages.Count == 0)
                call.Line("  " + ZText.Pick("none", "yok"));
            return true;
        }

        private static List<ZProject> FindProjects(string name) => ZNextgen.Projects.Where(x => ZNames.Same(x.Name, name) || x.Schematic != null && ZNames.Same(x.Schematic.Name, name)).ToList();

        private static bool NoProject(Call call, string name)
        {
            string close = ZNames.Closest(name, ZNextgen.Projects.Select(x => x.Name));
            call.Line(ZText.Pick(ZText.F("There is no running project called '{0}'.{1}", name, close == null ? string.Empty : ZText.F(" Did you mean '{0}'?", close)),
                ZText.FTr("'{0}' adında çalışan proje yok.{1}", name, close == null ? string.Empty : ZText.FTr(" '{0}' mı demek istedin?", close))));
            return false;
        }

        private static string PowerName(string guard)
        {
            string text;
            switch (guard)
            {
                case "command": text = ZText.Pick("runs server commands", "sunucu komutu çalıştırır"); break;
                case "moderation": text = ZText.Pick("kicks or bans players", "oyuncu atar ya da banlar"); break;
                case "web": text = ZText.Pick("talks to the internet", "internete bağlanır"); break;
                default: text = guard; break;
            }

            return ZNextgen.IsAllowed(guard) ? text : text + ZText.Pick(" (blocked by the server config)", " (sunucu ayarı engelliyor)");
        }

        private static string Title(ZMod mod) => mod.Definition.Name + (string.IsNullOrEmpty(mod.Definition.Version) ? string.Empty : " v" + mod.Definition.Version) + " [" + mod.Id + "]";

        private static string State(ZMod mod)
        {
            if (!mod.Enabled)
                return ZText.Pick("off", "kapalı");
            int projects = mod.Projects.Count();
            return ZText.Pick(ZText.F("on, {0} maps and {1} packages running", mod.LoadedMaps.Count, projects),
                ZText.FTr("açık, {0} harita ve {1} paket çalışıyor", mod.LoadedMaps.Count, projects));
        }

        private static bool Mods(Call call)
        {
            if (!ZNextgen.Settings.ModsEnabled)
            {
                call.Line(ZText.Pick("Mods are switched off in the config (mods_enabled).", "Modlar ayarlardan kapalı (mods_enabled)."));
                return true;
            }

            call.Line(ZText.Pick(ZText.F("Mods in {0}:", ZPaths.Mods), ZText.FTr("{0} içindeki modlar:", ZPaths.Mods)));
            foreach (ZMod mod in ZMods.All)
                call.Line("  " + Title(mod) + " - " + State(mod) + (mod.Problems.Count > 0 ? ZText.Pick(ZText.F(", {0} problems (zamert mod info {1})", mod.Problems.Count, mod.Id),
                    ZText.FTr(", {0} sorun (zamert mod info {1})", mod.Problems.Count, mod.Id)) : string.Empty));
            foreach (KeyValuePair<string, string> broken in ZMods.Unreadable)
                call.Line("  " + broken.Key + " - " + broken.Value);
            if (ZMods.All.Count == 0 && !ZMods.Unreadable.Any())
                call.Line("  " + ZText.Pick("none. Put a .zmod file there.", "yok. Oraya bir .zmod dosyası koy."));
            return true;
        }

        private static bool Mod(Call call)
        {
            string action = call.Words.Count > 0 ? call.Words[0].ToLowerInvariant() : string.Empty;
            string id = call.Words.Count > 1 ? call.Words[1] : null;
            if (action != "info" && action != "enable" && action != "disable" && action != "reload" || id == null)
            {
                call.Line(ZText.Pick("Use: zamert mod info|enable|disable|reload <id>", "Kullanım: zamert mod info|enable|disable|reload <kimlik>"));
                return false;
            }

            ZMod mod = ZMods.Find(id);
            if (mod == null)
            {
                string close = ZNames.Closest(id, ZMods.All.Select(x => x.Id));
                call.Line(ZText.Pick(ZText.F("There is no mod '{0}'.{1}", id, close == null ? string.Empty : ZText.F(" Did you mean '{0}'?", close)),
                    ZText.FTr("'{0}' adında bir mod yok.{1}", id, close == null ? string.Empty : ZText.FTr(" '{0}' mı demek istedin?", close))));
                return false;
            }

            switch (action)
            {
                case "enable":
                    ZMods.SetEnabled(mod.Id, true);
                    if (ZMods.OffInConfig(mod.Id))
                        call.Line(ZText.Pick("It is listed in disabled_mods of the config, so it is off again after a restart. Remove it there to keep it on.",
                            "Ayarlardaki disabled_mods listesinde yazıyor, bu yüzden sunucu yeniden başlayınca yine kapanır. Açık kalması için oradan sil."));
                    break;
                case "disable":
                    ZMods.SetEnabled(mod.Id, false);
                    break;
                case "reload":
                    ZMods.Reload(mod.Id);
                    mod = ZMods.Find(mod.Id);
                    if (mod == null)
                    {
                        call.Line(ZText.Pick("The mod cannot be loaded any more; see zamert mods.", "Mod artık yüklenemiyor; zamert mods ile bak."));
                        return false;
                    }

                    break;
            }

            call.Line(Title(mod) + " - " + State(mod));
            if (!string.IsNullOrEmpty(mod.Definition.Author))
                call.Line("  " + ZText.Pick("by ", "yapan: ") + mod.Definition.Author);
            if (action == "info")
            {
                if (!string.IsNullOrEmpty(mod.Definition.Description))
                    call.Line("  " + mod.Definition.Description);
                if (mod.Definition.Maps.Count > 0)
                    call.Line("  " + ZText.Pick("maps: ", "haritalar: ") + string.Join(", ", mod.Definition.Maps.Select(x => x.Name)));
                if (mod.Definition.Spawns.Count > 0)
                    call.Line("  " + ZText.Pick("schematics in rooms: ", "odalara konan schematic'ler: ") + string.Join(", ", mod.Definition.Spawns.Select(x => x.Schematic + " @ " + x.Room)));
            }

            List<string> powers = mod.Powers();
            if (powers.Count > 0)
                call.Line("  " + ZText.Pick("it ", "bu mod ") + string.Join(", ", powers.Select(PowerName)));
            foreach (string problem in mod.Problems.Take(10))
                call.Line("  ! " + problem);
            return true;
        }

        private static bool Guide(Call call)
        {
            string wanted = call.Words.Count > 0 ? call.Words[0] : null;
            if (wanted != null && ZNames.Same(wanted, "all"))
            {
                int count = ZRoomGuide.WriteAll();
                call.Line(ZText.Pick(ZText.F("Writing {0} room guides to {1}", count, ZRoomGuide.Folder), ZText.FTr("{0} oda rehberi yazılıyor: {1}", count, ZRoomGuide.Folder)));
                return true;
            }

            Room room = wanted != null ? ZPlaces.FindRoom(wanted)
                : call.Player != null && call.Player.IsAlive ? call.Player.Room : null;
            if (room == null)
            {
                call.Line(wanted == null ? ZText.Pick("Use: zamert guide <room|all>, or stand in the room and type zamert guide.", "Kullanım: zamert guide <oda|all>, ya da odada durup zamert guide yaz.")
                    : ZText.Pick(ZText.F("There is no room '{0}' on this map.", wanted), ZText.FTr("Bu haritada '{0}' adında bir oda yok.", wanted)));
                return false;
            }

            string file = ZRoomGuide.Write(room);
            call.Line(ZText.Pick(ZText.F("Wrote the guide of {0} to {1}", room.Name, file), ZText.FTr("{0} odasının rehberi yazıldı: {1}", room.Name, file)));
            return true;
        }

        private static bool Where(Call call)
        {
            Player player = call.Player;
            if (player == null || !player.IsAlive)
            {
                call.Line(ZText.Pick("Use this command in the game while you are alive.", "Bu komutu oyunda, hayattayken kullan."));
                return false;
            }

            Room room = player.Room ?? (Room.TryGetRoomAtPosition(player.Position, out Room found) ? found : null);
            if (room == null)
            {
                call.Line(ZText.Pick("No room here. Stand inside the facility or on the surface.", "Burada oda yok. Tesisin içinde ya da yüzeyde dur."));
                return false;
            }

            string Local(Vector3 world)
            {
                Vector3 local = room.Transform.InverseTransformPoint(world);
                return ZNames.Number(local.x) + ", " + ZNames.Number(local.y) + ", " + ZNames.Number(local.z);
            }

            int floors = FpcStateProcessor.Mask & ~LayerMask.GetMask("Player", "Hitbox");
            Vector3 feet = Physics.Raycast(player.Position, Vector3.down, out RaycastHit floor, 3f, floors, QueryTriggerInteraction.Ignore) ? floor.point : player.Position;
            float facing = (Quaternion.Inverse(room.Rotation) * Quaternion.Euler(0f, player.LookRotation.y, 0f)).eulerAngles.y;
            call.Line(ZText.Pick("Room: ", "Oda: ") + room.Name);
            call.Line(ZText.Pick("Position (where you stand): ", "Konum (durduğun yer): ") + Local(feet));
            if (Physics.Raycast(player.Camera.position, player.Camera.forward, out RaycastHit aim, 100f, floors, QueryTriggerInteraction.Ignore))
                call.Line(ZText.Pick("Position (where you look): ", "Konum (baktığın yer): ") + Local(aim.point));
            call.Line(ZText.Pick("Rotation (the way you face): ", "Yön (baktığın yön): ") + ZNames.Number(Mathf.Round(facing)));
            return true;
        }

        private static bool Reload(Call call)
        {
            if (call.Words.Count == 0)
            {
                int packages = ZNextgen.LoadPackages();
                int schematics = 0;
                foreach (ZProject project in ZNextgen.Projects.Where(x => !x.IsPackage && x.SourceFile != null).ToArray())
                    if (ZNextgen.Reload(project))
                        schematics++;
                call.Line(ZText.Pick(ZText.F("Loaded {0} packages and {1} schematics again.", packages, schematics),
                    ZText.FTr("{0} paket ve {1} schematic yeniden yüklendi.", packages, schematics)));
                return true;
            }

            string name = call.Words[0];
            List<ZProject> targets = FindProjects(name);
            if (targets.Count == 0)
            {
                if (name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || !File.Exists(Path.Combine(ZPaths.Packages, name + ".json")))
                    return NoProject(call, name);
                call.Line(ZText.Pick(ZText.F("'{0}' is not running. 'zamert reload' without a name loads every package file again.", name),
                    ZText.FTr("'{0}' çalışmıyor. Adsız 'zamert reload' bütün paket dosyalarını yeniden yükler.", name)));
                return false;
            }

            string shown = targets[0].Name;
            if (targets.Any(x => x.SourceFile == null))
            {
                call.Line(ZText.Pick(ZText.F("'{0}' was not loaded from a file, so it cannot be loaded again.", shown),
                    ZText.FTr("'{0}' bir dosyadan yüklenmedi, yeniden yüklenemez.", shown)));
                return false;
            }

            int loaded = targets.Count(x => ZNextgen.Reload(x));
            if (loaded < targets.Count)
            {
                call.Line(ZText.Pick(ZText.F("'{0}' could not be loaded again. Its file is missing or has a mistake; see the server console.", shown),
                    ZText.FTr("'{0}' yeniden yüklenemedi. Dosyası yok ya da hatalı; sunucu konsoluna bak.", shown)));
                return false;
            }

            call.Line(ZText.Pick(ZText.F("Loaded '{0}' again{1}", shown, loaded > 1 ? ZText.F(" ({0} copies).", loaded) : "."),
                ZText.FTr("'{0}' yeniden yüklendi{1}", shown, loaded > 1 ? ZText.FTr(" ({0} kopya).", loaded) : ".")));
            return true;
        }

        private static bool Errors(Call call)
        {
            if (call.Words.Count > 0 && ZNames.Same(call.Words[0], "clear"))
            {
                ZLog.ClearProblems();
                call.Line(ZText.Pick("All problems forgotten.", "Bütün sorunlar unutuldu."));
                return true;
            }

            IReadOnlyList<ZLog.Entry> recent = ZLog.Recent;
            if (recent.Count == 0)
            {
                call.Line(ZText.Pick("No problems.", "Sorun yok."));
                return true;
            }

            call.Line(ZText.Pick(ZText.F("Problems, newest first ({0}):", recent.Count), ZText.FTr("Sorunlar, en yeni önce ({0}):", recent.Count)));
            foreach (ZLog.Entry entry in recent.Take(12))
                call.Line("  " + entry);
            return true;
        }

        private static bool Trace(Call call)
        {
            string word = call.Words.Count == 0 ? string.Empty : call.Words[0].ToLowerInvariant();
            if (word != "on" && word != "off")
            {
                call.Line(ZText.Pick(ZText.F("Use: zamert trace on|off. Tracing is {0} now.", ZNextgen.Tracing ? "on" : "off"),
                    ZText.FTr("Kullanım: zamert trace on|off. İzleme şu an {0}.", ZNextgen.Tracing ? "açık" : "kapalı")));
                return false;
            }

            ZNextgen.Tracing = word == "on";
            call.Line(ZText.Pick(ZText.F("Tracing is {0}.", word), ZText.FTr("İzleme {0}.", word == "on" ? "açıldı" : "kapatıldı")));
            return true;
        }

        private static bool Variables(Call call)
        {
            List<ZProject> projects = ZNextgen.Projects.ToList();
            if (call.Words.Count > 0)
            {
                projects = FindProjects(call.Words[0]);
                if (projects.Count == 0)
                    return NoProject(call, call.Words[0]);
            }

            foreach (ZProject project in projects)
            {
                List<string> lines = project.Variables.Dump().Select(x => x.Key + " = " + Short(x.Value)).OrderBy(x => x, StringComparer.Ordinal).ToList();
                call.Line(project.Name + ": " + (lines.Count == 0 ? ZText.Pick("no values yet", "henüz değer yok") : string.Empty));
                foreach (string line in lines.Take(40))
                    call.Line("  " + line);
                if (lines.Count > 40)
                    call.Line("  … " + (lines.Count - 40));
            }

            if (call.Words.Count == 0)
            {
                List<string> server = ZVariables.DumpServer().Select(x => x.Key + " = " + Short(x.Value)).OrderBy(x => x, StringComparer.Ordinal).ToList();
                if (server.Count > 0)
                    call.Line(ZText.Pick("Shared by the whole server:", "Bütün sunucuda ortak:"));
                foreach (string line in server.Take(40))
                    call.Line("  " + line);
            }

            return true;
        }

        private static string Short(object value)
        {
            string text = ZValues.ToText(value).Replace('\n', ' ');
            return text.Length > 80 ? text.Substring(0, 80) + "…" : text;
        }

        private static ZCommandDef Inputs(string name, params ZFieldDef[] inputs)
        {
            ZCommandDef definition = new ZCommandDef { Name = name };
            definition.Inputs.AddRange(inputs);
            return definition;
        }

        private static bool Read(Call call, string sub, ZCommandDef definition, out List<object> values)
        {
            string usage = "zamert " + sub + string.Concat(definition.Inputs.Select(x => x.Optional ? " [" + x.Name + "]" : " <" + x.Name + ">"));
            if (ZCommandInputs.TryRead(definition, usage, call.Typed, call.Player, out values, out string problem))
                return true;
            call.Line(problem);
            return false;
        }

        private static string Names(List<object> players)
        {
            List<string> names = players.OfType<Player>().Select(x => x.Nickname).ToList();
            return string.Join(", ", names.Take(5)) + (names.Count > 5 ? " …" : string.Empty);
        }

        private static bool Nobody(Call call)
        {
            call.Line(ZText.Pick("Nobody is on the server.", "Sunucuda kimse yok."));
            return false;
        }

        private static bool Signal(Call call)
        {
            if (!Read(call, "signal", Inputs("signal", new ZFieldDef { Name = "name", Type = "text" }, new ZFieldDef { Name = "player", Type = "player", Optional = true }), out List<object> values))
                return false;

            string name = (string)values[1];
            Player player = values[3] as Player;
            ZSignalEvent.Instance.Fire(x => ZNames.Same(x.ArgText("Name"), name), "signal", name, "player", player);
            call.Line(ZText.Pick(ZText.F("Signal '{0}' sent.", name), ZText.FTr("'{0}' sinyali gönderildi.", name)));
            return true;
        }

        private static bool Give(Call call)
        {
            if (!Read(call, "give", Inputs("give", new ZFieldDef { Name = "player", Type = "players" }, new ZFieldDef { Name = "item", Type = "item" }), out List<object> values))
                return false;

            List<object> players = (List<object>)values[1];
            if (players.Count == 0)
                return Nobody(call);

            string item = (string)values[3];
            List<object> given = new List<object>();
            List<object> failed = new List<object>();
            foreach (Player player in players.OfType<Player>())
            {
                bool ammo = ZItems.TryType(item, out ItemType type) && ZItems.IsAmmo(type);
                if (player.IsAlive && (ZItems.Give(player, item) != null || ammo))
                    given.Add(player);
                else
                    failed.Add(player);
            }

            if (given.Count > 0)
                call.Line(ZText.Pick(ZText.F("Gave {0} to {1}.", item, Names(given)), ZText.FTr("{0} verildi: {1}", item, Names(given))));
            if (failed.Count > 0)
                call.Line(ZText.Pick(ZText.F("{0} cannot get it now (not alive, full inventory or a limit).", Names(failed)),
                    ZText.FTr("Şu an alamayanlar: {0} (ölü, envanter dolu ya da sınıra ulaşıldı).", Names(failed))));
            return failed.Count == 0;
        }

        private static bool Role(Call call)
        {
            if (!Read(call, "role", Inputs("role", new ZFieldDef { Name = "player", Type = "players" }, new ZFieldDef { Name = "role", Type = "role" }), out List<object> values))
                return false;

            List<object> players = (List<object>)values[1];
            if (players.Count == 0)
                return Nobody(call);

            string role = ZValues.ToText(values[3]);
            List<object> changed = new List<object>();
            foreach (Player player in players.OfType<Player>().ToList())
                if (ZRoles.Assign(player, role))
                    changed.Add(player);
            if (changed.Count > 0)
                call.Line(ZText.Pick(ZText.F("Gave the role {0} to {1}.", role, Names(changed)), ZText.FTr("{0} rolü verildi: {1}", role, Names(changed))));
            if (changed.Count < players.Count)
                call.Line(ZText.Pick("Some could not get the role now.", "Bazıları şu an bu rolü alamıyor."));
            return changed.Count == players.Count;
        }

        private static bool Items(Call call)
        {
            List<string> ids = (ZItems.Custom?.Ids ?? new string[0]).OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList();
            call.Line(ZText.Pick(ZText.F("{0} custom items{1}", ids.Count, ids.Count > 0 ? ":" : "."), ZText.FTr("{0} özel eşya{1}", ids.Count, ids.Count > 0 ? ":" : ".")));
            foreach (string id in ids.Take(60))
                call.Line("  " + id);
            if (ids.Count > 60)
                call.Line("  … " + (ids.Count - 60));
            return true;
        }

        private static bool Roles(Call call)
        {
            List<string> ids = (ZRoles.Custom?.Ids ?? new string[0]).OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList();
            call.Line(ZText.Pick(ZText.F("{0} custom roles{1}", ids.Count, ids.Count > 0 ? ":" : "."), ZText.FTr("{0} özel rol{1}", ids.Count, ids.Count > 0 ? ":" : ".")));
            foreach (string id in ids.Take(60))
                call.Line("  " + id);
            if (ids.Count > 60)
                call.Line("  … " + (ids.Count - 60));
            return true;
        }

        private static bool Catalog(Call call)
        {
            string path = ZPaths.Catalog;
            call.Line(File.Exists(path)
                ? ZText.Pick("The block catalog for Unity is here: ", "Unity için blok kataloğu burada: ") + path
                : ZText.Pick("The block catalog does not exist yet. It is written when the server starts: ", "Blok kataloğu henüz yok. Sunucu açılırken yazılır: ") + path);
            return true;
        }

        private static bool Data(Call call)
        {
            if (call.Words.Count == 0 || !ZNames.Same(call.Words[0], "delete") || call.Words.Count < 2)
            {
                call.Line(ZText.Pick("Use: zamert data delete <project> [userId]", "Kullanım: zamert data delete <proje> [kullanıcıKimliği]"));
                return false;
            }

            string name = call.Words[1];
            string user = call.Words.Count > 2 ? UserId(call.Words[2]) : null;
            bool known = name == "_server" || ZNextgen.Projects.Any(x => ZNames.Same(x.Name, name)) || File.Exists(Path.Combine(ZPaths.Data, ZPaths.SafeName(name) + ".json"));
            if (!known)
            {
                string close = ZNames.Closest(name, ZNextgen.Projects.Select(x => x.Name));
                call.Line(ZText.Pick(ZText.F("There is no saved data for '{0}'.{1}", name, close == null ? string.Empty : ZText.F(" Did you mean '{0}'?", close)),
                    ZText.FTr("'{0}' için kayıtlı veri yok.{1}", name, close == null ? string.Empty : ZText.FTr(" '{0}' mı demek istedin?", close))));
                return false;
            }

            ZProject project = ZNextgen.Projects.FirstOrDefault(x => ZNames.Same(x.Name, name));
            int count = ZStorage.Delete(project?.Name ?? name, user);
            call.Line(ZText.Pick(ZText.F("Deleted {0} saved values of '{1}'{2}. A running project keeps the values it already loaded until: zamert reload {1}", count, name, user == null ? string.Empty : ZText.F(" for {0}", user)),
                ZText.FTr("'{0}' için{1} {2} kayıtlı değer silindi. Çalışan proje, yüklediği değerleri şu komuta kadar tutar: zamert reload {0}", name, user == null ? string.Empty : ZText.FTr(" {0} oyuncusunun", user), count)));
            return true;
        }

        private static string UserId(string typed)
        {
            if (typed.IndexOf('@') >= 0)
                return typed;

            Player player = ZValues.FindPlayer(typed);
            if (player != null && !player.IsDummy && !player.IsHost && !string.IsNullOrEmpty(player.UserId))
                return player.UserId;
            return typed.Length == 17 && typed.All(char.IsDigit) ? typed + "@steam" : typed;
        }

        private static bool Audio(Call call)
        {
            int cleared = ZamertAudio.ForgetCachedClips();
            call.Line(ZText.Pick(ZText.F("Cleared {0} cached audio clips. The next playback loads them again.", cleared),
                ZText.FTr("{0} ses kaydı bellekten silindi. Bir sonraki çalışta yeniden yüklenecek.", cleared)));
            return true;
        }

        private static bool Prefabs(Call call)
        {
            string filter = call.Words.Count > 0 ? call.Words[0] : string.Empty;
            ZamertPrefabRegistry.Refresh();
            List<string> names = new List<string>();
            foreach (string prefabName in ZamertPrefabRegistry.PrefabNames)
            {
                if (!string.IsNullOrEmpty(filter) && prefabName.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0)
                    continue;
                names.Add(prefabName);
            }

            names.Sort(StringComparer.OrdinalIgnoreCase);
            string location = typeof(ZAMERTPlugin).Assembly.Location;
            string directory = string.IsNullOrEmpty(location) ? ZPaths.Root : Path.GetDirectoryName(location);
            Directory.CreateDirectory(directory);
            string file = Path.Combine(directory, "ZAMERT-prefabs.txt");
            File.WriteAllLines(file, names.ToArray());

            int shown = Math.Min(12, names.Count);
            StringBuilder builder = new StringBuilder();
            builder.Append(ZText.Pick(ZText.F("{0} network prefabs. Full list: ", names.Count), ZText.FTr("{0} ağ prefab'ı. Tam liste: ", names.Count))).Append(file);
            if (shown > 0)
            {
                builder.Append(" | ");
                builder.Append(string.Join(", ", names.GetRange(0, shown).ToArray()));
            }

            call.Line(builder.ToString());
            return true;
        }
    }
}
