using System;
using System.Collections.Generic;
using System.Linq;

namespace ZamertNext
{
    public sealed class ZProgram
    {
        public ZBundle Bundle;
        public ZDiagnostics Diagnostics = new ZDiagnostics();
        public List<ZScriptCode> Scripts = new List<ZScriptCode>();

        public Dictionary<string, ZRoutineCode> Routines = new Dictionary<string, ZRoutineCode>(ZNames.Comparer);

        public Dictionary<object, ZNode> Defaults = new Dictionary<object, ZNode>();

        private readonly Dictionary<object, Dictionary<string, ZNode>> _fields = new Dictionary<object, Dictionary<string, ZNode>>();

        internal void SetField(object owner, string field, ZNode node)
        {
            if (!_fields.TryGetValue(owner, out Dictionary<string, ZNode> map))
                _fields[owner] = map = new Dictionary<string, ZNode>(StringComparer.Ordinal);
            map[field] = node;
        }

        public ZNode Field(object owner, string field)
        {
            return owner != null && _fields.TryGetValue(owner, out Dictionary<string, ZNode> map) && map.TryGetValue(field, out ZNode node) ? node : null;
        }
    }

    public sealed class ZScriptCode
    {
        public ZScriptDef Def;
        public List<ZTriggerCode> Triggers = new List<ZTriggerCode>();
        public Dictionary<string, ZRoutineCode> Routines = new Dictionary<string, ZRoutineCode>(ZNames.Comparer);
    }

    public sealed class ZRoutineCode
    {
        public ZRoutineDef Def;
        public List<ZBlockCode> Blocks = new List<ZBlockCode>();
        public bool Broken;
    }

    public sealed class ZTriggerCode
    {
        public ZTriggerDef Def;
        public ZEventDef Event;
        public ZPlace Place;

        public ZNode[] Args = new ZNode[0];

        public List<ZNode> Conditions = new List<ZNode>();
        public List<ZBlockCode> Blocks = new List<ZBlockCode>();

        public bool Broken;
    }

    public sealed class ZBlockCode
    {
        public ZBlockDef Def;
        public ZActionDef Action;
        public ZPlace Place;

        public ZNode[] Args = new ZNode[0];

        public ZNode Store;
        public List<ZBlockCode> Body = new List<ZBlockCode>();
        public List<ZBlockCode> Else = new List<ZBlockCode>();

        public ZRoutineCode Routine;

        public Dictionary<string, ZNode> Inputs;

        public ZFunctionDef Function;
    }

    public sealed class ZKnownNames
    {
        public HashSet<string> Items = new HashSet<string>(ZNames.Comparer);
        public HashSet<string> Roles = new HashSet<string>(ZNames.Comparer);
        public HashSet<string> Zones = new HashSet<string>(ZNames.Comparer);
        public HashSet<string> Loot = new HashSet<string>(ZNames.Comparer);
        public HashSet<string> Npcs = new HashSet<string>(ZNames.Comparer);

        public static ZKnownNames From(IEnumerable<ZBundle> bundles)
        {
            ZKnownNames names = new ZKnownNames();
            foreach (ZBundle bundle in bundles)
            {
                if (bundle == null)
                    continue;

                ZRepair.Repair(bundle);
                Add(names.Items, bundle.Items.Select(x => x.Id));
                Add(names.Roles, bundle.Roles.Select(x => x.Id));
                Add(names.Zones, bundle.Zones.Select(x => x.Id));
                Add(names.Loot, bundle.Loot.Select(x => x.Id));
                Add(names.Npcs, bundle.Npcs.Select(x => x.Id));
            }

            return names;
        }

        private static void Add(HashSet<string> names, IEnumerable<string> ids)
        {
            foreach (string id in ids)
                if (!string.IsNullOrEmpty(id))
                    names.Add(id);
        }
    }

    public sealed class ZCompiler
    {
        public const string ThisSymbol = "this";

        public const int MaxNesting = 100;

        private enum Waited
        {
            No,
            Maybe,
            Yes,
        }

        private sealed class Context
        {
            public ZScope Scope;

            public ZScope Flat;

            public ZScriptCode Script;
            public ZEventDef Event;
            public ZRoutineDef Routine;

            public ZType Returns;

            public int Loops;
            public Waited Waited;

            public ZType SwitchType;

            public string Parent;

            public int Depth;

            public bool Aside;

            public bool Alternatives;

            public Context Inner(ZScope scope = null)
            {
                return new Context
                {
                    Scope = scope ?? Scope,
                    Flat = Flat,
                    Script = Script,
                    Event = Event,
                    Routine = Routine,
                    Returns = Returns,
                    Loops = Loops,
                    Waited = Waited,
                    Aside = Aside,
                    Depth = Depth + 1,
                };
            }
        }

        private readonly ZCatalog _catalog;
        private readonly ZBundle _bundle;
        private readonly ZKnownNames _known;
        private readonly ZProgram _program;
        private readonly ZScope _root = new ZScope();

        private readonly Dictionary<ZRoutineDef, Waited> _waits = new Dictionary<ZRoutineDef, Waited>();

        private ZDiagnostics Diagnostics => _program.Diagnostics;

        private ZCompiler(ZCatalog catalog, ZBundle bundle, ZKnownNames known)
        {
            ZRepair.Repair(bundle);
            _catalog = catalog;
            _bundle = bundle;
            _known = known ?? new ZKnownNames();
            _program = new ZProgram { Bundle = bundle };
        }

        public static ZProgram Compile(ZCatalog catalog, ZBundle bundle, ZKnownNames known = null)
        {
            ZCompiler compiler = new ZCompiler(catalog, bundle, known);
            compiler.Run();
            return compiler._program;
        }

        public static ZScope ScopeAt(ZCatalog catalog, ZBundle bundle, string scriptId, string triggerId, string blockId, ZKnownNames known = null)
        {
            ZCompiler compiler = new ZCompiler(catalog, bundle, known) { _wantedScript = scriptId, _wantedTrigger = triggerId, _wantedBlock = blockId };
            compiler.Run();
            return compiler._foundScope ?? compiler._foundTriggerScope;
        }

        public static ZScope PlayerScope(ZCatalog catalog, ZBundle bundle)
        {
            ZCompiler compiler = new ZCompiler(catalog, bundle, null);
            compiler.DeclareRoot();
            return compiler.PlayerScope();
        }

        private string _wantedScript;
        private string _wantedTrigger;
        private string _wantedBlock;
        private bool _looking;
        private ZScope _foundScope;
        private ZScope _foundTriggerScope;

        private static ZPlace Place(string en, string tr, string definition = null) => new ZPlace { Label = ZText.Pick(en, tr), Definition = definition };

        private void Run()
        {
            GiveScriptIds();
            DeclareRoot();
            CompileDefinitions();
            FindWaits();
            CompileRoutines(_bundle.Functions, _program.Routines, _root, null, null);
            foreach (ZScriptDef script in _bundle.Scripts)
                CompileScript(script);
        }

        private void GiveScriptIds()
        {
            HashSet<string> taken = new HashSet<string>(_bundle.Scripts.Select(x => x.Id).Where(x => !string.IsNullOrWhiteSpace(x)), ZNames.Comparer);
            HashSet<string> given = new HashSet<string>(ZNames.Comparer);
            foreach (ZScriptDef script in _bundle.Scripts)
            {
                if (!string.IsNullOrWhiteSpace(script.Id) && given.Add(script.Id))
                    continue;

                string root = string.IsNullOrWhiteSpace(script.Id) ? "script" : script.Id;
                int number = 2;
                while (!taken.Add(script.Id = root + "-" + number))
                    number++;
                given.Add(script.Id);
            }
        }

        private void DeclareRoot()
        {
            foreach (ZSettingDef setting in _bundle.Settings)
            {
                ZPlace place = Place("Settings", "Ayarlar").With(setting.Name, setting.Name);
                if (!CheckName(setting.Name, _root, place))
                    continue;

                ZType type = CheckType(ZType.Parse(setting.Type), place);
                setting.Type = Spelled(setting.Type, type);
                _root.Declare(new ZSymbol { Name = setting.Name, Type = type, Kind = ZSymbolKind.Setting, Definition = setting, Help = new ZText(setting.Description) });
                if (!string.IsNullOrEmpty(setting.Default))
                    _program.Defaults[setting] = Plain(setting.Default, type, place);
            }

            DeclareVariables(_bundle.Variables, _root, Place("Variables", "Değişkenler"), false);
        }

        private void DeclareVariables(List<ZVariableDef> variables, ZScope scope, ZPlace place, bool script)
        {
            foreach (ZVariableDef variable in variables)
            {
                ZPlace own = place.With(variable.Name, variable.Name);
                if (!CheckName(variable.Name, scope, own))
                    continue;

                ZType type = CheckType(ZType.Parse(variable.Type), own);
                variable.Type = Spelled(variable.Type, type);
                if (script)
                    variable.Scope = ZScopes.Script;
                else if (!ZNames.Same(variable.Scope, ZScopes.Server))
                    variable.Scope = ZScopes.Project;

                if (variable.Saved && !CanSave(type))
                {
                    Diagnostics.Error(own, "Only numbers, texts, yes/no, positions, colours and lists of them can be saved.",
                        "Sadece sayı, yazı, evet/hayır, konum, renk ve bunların listeleri kaydedilebilir.");
                }

                scope.Declare(new ZSymbol
                {
                    Name = variable.Name, Type = type, Kind = ZSymbolKind.Variable, Writable = true, Definition = variable, Help = new ZText(variable.Note),
                });

                if (variable.Default == null || variable.Default.IsEmpty)
                    continue;

                ZNode value = variable.Default.Object != null
                    ? new ZObjectNode { Object = variable.Default.Object, Type = ZType.SceneObject }
                    : Plain(variable.Default.Value, type, own);
                if (value != null && !_catalog.CanConvert(value.Type, type))
                    Diagnostics.Error(own, "The starting value does not fit the type.", "Başlangıç değeri tipe uymuyor.");
                else
                    _program.Defaults[variable] = value;
            }
        }

        private static bool CanSave(ZType type)
        {
            if (type.IsList)
                return CanSave(type.Element);
            return type.Kind != ZKind.Object && type.Kind != ZKind.Nothing;
        }

        private bool CheckName(string name, ZScope scope, ZPlace place)
        {
            if (!ZNames.IsIdentifier(name))
            {
                Diagnostics.Error(place, ZText.F("'{0}' cannot be a name. Use letters, digits and _, starting with a letter.", name),
                    ZText.FTr("'{0}' isim olamaz. Harfle başla; harf, rakam ve _ kullan.", name));
                return false;
            }

            if (ZParser.IsReserved(name) || ZNames.Same(name, ThisSymbol) || ZNames.Same(name, ZBinder.PlayerSymbol) || _catalog.FindGlobal(name) != null)
            {
                Diagnostics.Error(place, ZText.F("'{0}' is already used by ZAMERT. Pick another name.", name),
                    ZText.FTr("'{0}' ismini ZAMERT kullanıyor. Başka bir isim seç.", name));
                return false;
            }

            if (scope.HasOwn(name))
            {
                Diagnostics.Error(place, ZText.F("There are two things called '{0}'.", name), ZText.FTr("'{0}' adında iki şey var.", name));
                return false;
            }

            return true;
        }

        private ZType Known(ZType type)
        {
            switch (type.Kind)
            {
                case ZKind.List:
                    ZType element = Known(type.Element);
                    return element == null ? null : ZType.List(element);
                case ZKind.Enum:
                    ZEnumDef enumeration = _catalog.FindEnum(type.Name);
                    return enumeration == null ? null : ZType.Enum(enumeration.Name);
                case ZKind.Object:
                    ZTypeDef found = _catalog.FindType(type.Name);
                    if (found != null)
                        return ZType.Object(found.Name);

                    ZEnumDef named = _catalog.FindEnum(type.Name);
                    return named == null ? null : ZType.Enum(named.Name);
                default:
                    return type;
            }
        }

        private ZType CheckType(ZType type, ZPlace place)
        {
            ZType known = Known(type);
            if (known != null)
                return known;

            while (type.IsList)
                type = type.Element;
            string name = ZNames.Short(type.Name);
            Diagnostics.Error(place, ZText.F("There is no type called '{0}'.", name), ZText.FTr("'{0}' adında bir tip yok.", name));
            return ZType.Any;
        }

        private static string Spelled(string written, ZType type) => string.IsNullOrWhiteSpace(written) || type.IsAny ? written : type.ToString();

        private ZNode Plain(string text, ZType type, ZPlace place)
        {
            if (type.Kind == ZKind.Text)
                return new ZLiteral { Value = text, Type = ZType.Text };
            return new ZBinder(_catalog, new ZScope(), Diagnostics, place).Expression(text, type);
        }

        private void CompileDefinitions()
        {
            CheckIds(_bundle.Items.Select(x => x.Id), new ZText("Custom items", "Özel eşyalar"));
            CheckIds(_bundle.Roles.Select(x => x.Id), new ZText("Custom roles", "Özel roller"));
            CheckIds(_bundle.Commands.Select(x => x.Id), new ZText("Commands", "Komutlar"));
            CheckIds(_bundle.Menus.Select(x => x.Id), new ZText("Menus", "Menüler"));
            CheckIds(_bundle.Zones.Select(x => x.Id), new ZText("Zones", "Bölgeler"));
            CheckIds(_bundle.Points.Select(x => x.Id), new ZText("Points", "Noktalar"));
            CheckIds(_bundle.Huds.Select(x => x.Id), new ZText("HUD", "HUD"));
            CheckIds(_bundle.Recipes.Select(x => x.Id), new ZText("914 recipes", "914 tarifleri"));
            CheckIds(_bundle.Loot.Select(x => x.Id), new ZText("Loot tables", "Ganimet tabloları"));
            CheckIds(_bundle.Npcs.Select(x => x.Id), new ZText("NPCs", "NPC'ler"));

            foreach (ZItemDef item in _bundle.Items)
            {
                ZPlace place = Place("Item " + item.Id, "Eşya " + item.Id, "item:" + item.Id);
                item.BaseItem = RequireEnum("ItemType", item.BaseItem, place.With("BaseItem", ZText.Pick("Base item", "Temel eşya")));
                RequireEnums("RoleTypeId", item.AllowedRoles, place.With("AllowedRoles", ZText.Pick("Allowed roles", "İzinli roller")));
                foreach (ZSpawnDef spawn in item.Spawns)
                    CheckSpawn(spawn, place);
            }

            foreach (ZRoleDef role in _bundle.Roles)
            {
                ZPlace place = Place("Role " + role.Id, "Rol " + role.Id, "role:" + role.Id);
                role.BaseRole = RequireEnum("RoleTypeId", role.BaseRole, place.With("BaseRole", ZText.Pick("Base role", "Temel rol")));
                RequireEnums("RoleTypeId", role.Replaces, place.With("Replaces", ZText.Pick("Replaces", "Yerine geçtiği roller")));
                RequireEnums("Team", role.FriendlyTeams, place.With("FriendlyTeams", ZText.Pick("Friendly teams", "Dost takımlar")));
                for (int i = 0; i < role.Items.Count; i++)
                    role.Items[i] = CheckItem(role.Items[i], place.With("Items", ZText.Pick("Items", "Eşyalar")));
                foreach (ZAmmoDef ammo in role.Ammo)
                    ammo.Ammo = RequireEnum("ItemType", ammo.Ammo, place.With("Ammo", ZText.Pick("Ammo", "Mermi")));
                foreach (ZEffectDef effect in role.Effects)
                    effect.Effect = RequireList("effects", effect.Effect, place.With("Effects", ZText.Pick("Effects", "Etkiler")));
                foreach (ZSpawnDef spawn in role.Spawns)
                    CheckSpawn(spawn, place);
                PlayerText(role, nameof(role.Info), role.Info, place);
                PlayerText(role, nameof(role.SpawnHint), role.SpawnHint, place);
                PlayerText(role, nameof(role.SpawnBroadcast), role.SpawnBroadcast, place);
                PlayerText(role, nameof(role.SpawnCassie), role.SpawnCassie, place);
                PlayerText(role, nameof(role.DeathCassie), role.DeathCassie, place);
            }

            foreach (ZHudDef hud in _bundle.Huds)
            {
                ZPlace place = Place("HUD " + hud.Id, "HUD " + hud.Id, "hud:" + hud.Id);
                PlayerText(hud, nameof(hud.Text), hud.Text, place);
                if (hud.IsPanel && !hud.IsBar)
                    PlayerText(hud, nameof(hud.Title), hud.Title, place);
                if (hud.IsBar)
                {
                    if (string.IsNullOrWhiteSpace(hud.Value))
                        Diagnostics.Error(place, "The bar has no value. Give it a number from 0 to 100.", "Çubuğun değeri yok. 0 ile 100 arasında bir sayı ver.");
                    else
                        _program.SetField(hud, nameof(hud.Value),
                            new ZBinder(_catalog, PlayerScope(), Diagnostics, place.With("Value", ZText.Pick("Value", "Değer"))).Expression(hud.Value, ZType.Number));
                }

                if (!string.IsNullOrWhiteSpace(hud.VisibleWhen))
                {
                    _program.SetField(hud, nameof(hud.VisibleWhen),
                        new ZBinder(_catalog, PlayerScope(), Diagnostics, place.With("VisibleWhen", ZText.Pick("Visible when", "Ne zaman görünür"))).Expression(hud.VisibleWhen, ZType.Bool));
                }
            }

            foreach (ZRecipeDef recipe in _bundle.Recipes)
            {
                ZPlace place = Place("Recipe " + recipe.Id, "Tarif " + recipe.Id, "recipe:" + recipe.Id);
                recipe.Input = CheckItem(recipe.Input, place.With("Input", ZText.Pick("Input", "Girdi")));
                if (!string.IsNullOrEmpty(recipe.Setting))
                    recipe.Setting = RequireEnum("Scp914KnobSetting", recipe.Setting, place.With("Setting", ZText.Pick("Setting", "Ayar")));
                if (recipe.Outcomes.Count == 0)
                    Diagnostics.Error(place, "The recipe has no outcome.", "Tarifin sonucu yok.");
                foreach (ZOutcomeDef outcome in recipe.Outcomes)
                    if (!ZNames.Same(outcome.Item, "None") && !ZNames.Same(outcome.Item, "Same"))
                        outcome.Item = CheckItem(outcome.Item, place.With("Outcomes", ZText.Pick("Outcomes", "Sonuçlar")));
            }

            foreach (ZLootDef loot in _bundle.Loot)
            {
                ZPlace place = Place("Loot table " + loot.Id, "Ganimet tablosu " + loot.Id, "loot:" + loot.Id);
                foreach (ZLootEntryDef entry in loot.Entries)
                    if (!ZNames.Same(entry.Item, "None"))
                        entry.Item = CheckItem(entry.Item, place.With("Entries", ZText.Pick("Entries", "İçerik")));
            }

            foreach (ZNpcDef npc in _bundle.Npcs)
            {
                ZPlace place = Place("NPC " + npc.Id, "NPC " + npc.Id, "npc:" + npc.Id);
                npc.Role = RequireEnum("RoleTypeId", npc.Role, place.With("Role", ZText.Pick("Role", "Rol")));
                if (!string.IsNullOrWhiteSpace(npc.CustomRole))
                {
                    RequireShared(place.With("CustomRole", ZText.Pick("Custom role", "Özel rol")), "custom role", "özel rol", npc.CustomRole,
                        _bundle.Roles.Select(x => x.Id), _known.Roles);
                }

                for (int i = 0; i < npc.Items.Count; i++)
                    npc.Items[i] = CheckItem(npc.Items[i], place.With("Items", ZText.Pick("Items", "Eşyalar")));
                foreach (string point in npc.Patrol)
                    if (!_bundle.Points.Any(x => ZNames.Same(x.Id, point)))
                        Missing(place.With("Patrol", ZText.Pick("Patrol", "Devriye")), "point", "nokta", point, _bundle.Points.Select(x => x.Id));
                if (npc.Point != null)
                    npc.Point.Room = CheckRoom(npc.Point.Room, place);
            }

            foreach (ZZoneDef zone in _bundle.Zones)
                zone.Room = CheckRoom(zone.Room, Place("Zone " + zone.Id, "Bölge " + zone.Id, "zone:" + zone.Id));
            foreach (ZPointDef point in _bundle.Points)
                point.Room = CheckRoom(point.Room, Place("Point " + point.Id, "Nokta " + point.Id, "point:" + point.Id));

            CompileCommands();

            foreach (ZMenuDef menu in _bundle.Menus)
            {
                ZPlace place = Place("Menu " + menu.Id, "Menü " + menu.Id, "menu:" + menu.Id);
                CheckIds(menu.Entries.Where(x => !ZNames.Same(x.Kind, "label")).Select(x => x.Id), new ZText(ZText.F("Menu {0}", menu.Id), ZText.FTr("Menü {0}", menu.Id)));
                foreach (ZMenuEntryDef entry in menu.Entries)
                {
                    ZPlace own = place.With(entry.Id, entry.Label);
                    if (ZNames.Same(entry.Kind, "slider") && entry.Max <= entry.Min)
                        Diagnostics.Error(own, "The slider's highest value must be above its lowest.", "Kaydırıcının en büyük değeri en küçüğünden büyük olmalı.");
                    if (ZNames.Same(entry.Kind, "dropdown") && entry.Options.Count == 0)
                        Diagnostics.Error(own, "The list has no options.", "Listede seçenek yok.");
                }
            }
        }

        private void CompileCommands()
        {
            HashSet<string>[] taken = { new HashSet<string>(ZNames.Comparer), new HashSet<string>(ZNames.Comparer), new HashSet<string>(ZNames.Comparer) };
            foreach (ZCommandDef command in _bundle.Commands)
            {
                ZPlace place = Place("Command " + command.Name, "Komut " + command.Name, "command:" + command.Id);
                if (string.IsNullOrWhiteSpace(command.Name) || command.Name.Any(char.IsWhiteSpace))
                    Diagnostics.Error(place, "A command name is one word without spaces.", "Komut adı boşluksuz tek kelime olmalı.");
                foreach (string alias in command.Aliases.Where(x => !string.IsNullOrWhiteSpace(x) && x.Trim().Any(char.IsWhiteSpace)))
                    Diagnostics.Warn(place, ZText.F("The alias '{0}' has spaces, so it is not used.", alias), ZText.FTr("'{0}' takma adında boşluk var, kullanılmıyor.", alias));
                if (!command.InPlayerConsole && !command.InRemoteAdmin && !command.InServerConsole)
                    Diagnostics.Warn(place, "The command is not available anywhere. Tick at least one place.", "Komut hiçbir yerde kullanılamıyor. En az bir yer seç.");

                bool[] consoles = { command.InPlayerConsole, command.InRemoteAdmin, command.InServerConsole };
                HashSet<string> own = new HashSet<string>(ZNames.Comparer);
                foreach (string name in new[] { command.Name }.Concat(command.Aliases))
                {
                    if (string.IsNullOrWhiteSpace(name) || !own.Add(name))
                        continue;

                    bool clash = false;
                    for (int i = 0; i < taken.Length; i++)
                        clash |= consoles[i] && !taken[i].Add(name);
                    if (clash)
                        Diagnostics.Error(place, ZText.F("Two commands are called '{0}'.", name), ZText.FTr("İki komutun adı aynı: '{0}'.", name));
                }

                CheckInputs(command, place);
            }
        }

        private void CheckInputs(ZCommandDef command, ZPlace place)
        {
            ZScope names = new ZScope();
            bool optional = false;
            for (int i = 0; i < command.Inputs.Count; i++)
            {
                ZFieldDef input = command.Inputs[i];
                ZPlace own = place.With(input.Name, input.Name);
                if (ZNames.Same(input.Name, ZBinder.PlayerSymbol))
                {
                    Diagnostics.Error(own, "'player' is whoever typed the command. Name the input differently, for example target.",
                        "'player' komutu yazan kişidir. Girdiye başka bir isim ver, örneğin hedef.");
                    continue;
                }

                ZType type = CheckType(InputType(input.Type), own);
                if (CheckName(input.Name, names, own))
                    names.DeclareLocal(input.Name, type);
                if (ZNames.Same(input.Type, "rest") && i < command.Inputs.Count - 1)
                {
                    Diagnostics.Error(own, ZText.F("'{0}' takes everything typed after it, so it must be last.", input.Name),
                        ZText.FTr("'{0}' kendisinden sonra yazılan her şeyi alır, bu yüzden en sonda olmalı.", input.Name));
                }

                if (optional && !input.Optional)
                    Diagnostics.Error(own, "An input that must be given cannot come after an optional one.", "Zorunlu girdi, isteğe bağlı girdiden sonra gelemez.");
                optional |= input.Optional;
            }
        }

        public static ZType InputType(string type)
        {
            string word = (type ?? string.Empty).Trim();

            if (word == "Item")
                return ZType.Object("Item");

            switch (word.ToLowerInvariant())
            {
                case "player": return ZType.Player;
                case "players": return ZType.Players;
                case "item": return ZType.Text;
                case "role": return ZType.Enum("RoleTypeId");
                case "rest": return ZType.Text;
                default: return ZType.Parse(word);
            }
        }

        private ZScope PlayerScope()
        {
            ZScope scope = new ZScope(_root);
            scope.DeclareLocal(ZBinder.PlayerSymbol, ZType.Player).Writable = false;
            return scope;
        }

        private void PlayerText(object owner, string field, string text, ZPlace place)
        {
            if (!string.IsNullOrEmpty(text))
                _program.SetField(owner, field, new ZBinder(_catalog, PlayerScope(), Diagnostics, place.With(field, ZNames.Humanize(field))).Template(text));
        }

        private void CheckIds(IEnumerable<string> ids, ZText where)
        {
            ZPlace place = new ZPlace { Label = where.ToString() };
            HashSet<string> seen = new HashSet<string>(ZNames.Comparer);
            foreach (string id in ids)
            {
                if (string.IsNullOrWhiteSpace(id))
                    Diagnostics.Error(place, "One of them has no id.", "Birinin kimliği (Id) boş.");
                else if (!seen.Add(id))
                    Diagnostics.Error(place, ZText.F("Two of them share the id '{0}'.", id), ZText.FTr("İkisinin kimliği aynı: '{0}'.", id));
            }
        }

        private string RequireEnum(string enumName, string value, ZPlace place)
        {
            ZEnumDef enumeration = _catalog.FindEnum(enumName);
            if (enumeration == null)
                return value;

            string found = enumeration.FindValue(value);
            if (found != null)
                return found;

            ZText noun = ZType.NounOfEnum(enumName);
            Missing(place, noun.En, noun.Tr, value, enumeration.Values);
            return value;
        }

        private void RequireEnums(string enumName, List<string> values, ZPlace place)
        {
            for (int i = 0; i < values.Count; i++)
                values[i] = RequireEnum(enumName, values[i], place);
        }

        private string RequireList(string list, string value, ZPlace place)
        {
            if (!_catalog.Lists.TryGetValue(list, out List<string> values))
                return value;

            string found = values.FirstOrDefault(x => ZNames.Same(x, value));
            if (found != null)
                return found;

            Missing(place, list == "effects" ? "effect" : list, list == "effects" ? "etki" : list, value, values);
            return value;
        }

        private string CheckRoom(string room, ZPlace place)
        {
            if (string.IsNullOrWhiteSpace(room))
                return room;
            if (ZNames.Same(room.Trim(), "Outside") && _catalog.FindEnum("RoomName")?.Values.Contains("SzExterior") == true)
                room = "SzExterior";
            return RequireEnum("RoomName", room, place.With("Room", ZText.Pick("Room", "Oda")));
        }

        private void Missing(ZPlace place, string en, string tr, string value, IEnumerable<string> known, bool warning = false)
        {
            string close = ZNames.Closest(value, known);
            string hintEn = close != null ? " Did you mean " + close + "?" : string.Empty;
            string hintTr = close != null ? " " + close + " mi demek istedin?" : string.Empty;
            string shown = ZNames.Short(value);
            string textEn = string.IsNullOrEmpty(value) ? "No " + en + " is chosen." : "There is no " + en + " called '" + shown + "'." + hintEn;
            string textTr = string.IsNullOrEmpty(value) ? "Seçilmemiş: " + tr + "." : "'" + shown + "' adında bir " + tr + " yok." + hintTr;
            Diagnostics.Add(warning ? ZSeverity.Warning : ZSeverity.Error, place, textEn, textTr, 0, value?.Length ?? 0, close);
        }

        private string CheckItem(string item, ZPlace place)
        {
            ZItemDef own = _bundle.Items.FirstOrDefault(x => ZNames.Same(x.Id, item));
            if (own != null)
                return own.Id;
            if (_known.Items.Contains(item ?? string.Empty))
                return item;

            ZEnumDef items = _catalog.FindEnum("ItemType");
            if (items == null)
                return item;
            string found = items.FindValue(item);
            if (found != null)
                return found;

            Missing(place, "item", "eşya", item, items.Values.Concat(_bundle.Items.Select(x => x.Id)), !string.IsNullOrEmpty(item));
            return item;
        }

        private void CheckSpawn(ZSpawnDef spawn, ZPlace place)
        {
            ZPlace own = place.With("Spawns", ZText.Pick("Spawns", "Doğma yerleri"));
            if (ZNames.Same(spawn.Where, "point") && !_bundle.Points.Any(x => ZNames.Same(x.Id, spawn.Target)))
                Missing(own, "point", "nokta", spawn.Target, _bundle.Points.Select(x => x.Id));
            else if (ZNames.Same(spawn.Where, "room"))
                spawn.Target = RequireEnum("RoomName", spawn.Target, own);
            else if (ZNames.Same(spawn.Where, "zone"))
                spawn.Target = RequireEnum("FacilityZone", spawn.Target, own);
            else if (ZNames.Same(spawn.Where, "pickup"))
                spawn.Target = RequireEnum("ItemType", spawn.Target, own);
            else if (ZNames.Same(spawn.Where, "role"))
                spawn.Target = RequireEnum("RoleTypeId", spawn.Target, own);
        }

        private void FindWaits()
        {
            List<KeyValuePair<ZRoutineDef, ZScriptDef>> all = _bundle.Functions.Select(x => new KeyValuePair<ZRoutineDef, ZScriptDef>(x, null))
                .Concat(_bundle.Scripts.SelectMany(script => script.Functions.Select(x => new KeyValuePair<ZRoutineDef, ZScriptDef>(x, script))))
                .ToList();
            bool changed = true;
            while (changed)
            {
                changed = false;
                foreach (KeyValuePair<ZRoutineDef, ZScriptDef> pair in all)
                {
                    Waited waits = WaitsIn(pair.Key.Blocks, pair.Value, 0);
                    if (waits > WaitsOfRoutine(pair.Key))
                    {
                        _waits[pair.Key] = waits;
                        changed = true;
                    }
                }
            }
        }

        private Waited WaitsOfRoutine(ZRoutineDef routine) => routine != null && _waits.TryGetValue(routine, out Waited waits) ? waits : Waited.No;

        private ZRoutineDef FindRoutine(string name, ZScriptDef script)
        {
            if (string.IsNullOrEmpty(name))
                return null;
            return script?.Functions.FirstOrDefault(x => ZNames.Same(x.Name, name)) ?? _bundle.Functions.FirstOrDefault(x => ZNames.Same(x.Name, name));
        }

        private Waited WaitsIn(List<ZBlockDef> blocks, ZScriptDef script, int depth)
        {
            Waited result = Waited.No;
            bool someLeft = false;
            foreach (ZBlockDef block in blocks)
            {
                if (block == null || block.Disabled)
                    continue;

                ZActionDef action = _catalog.FindAction(block.Type);
                if (action == null)
                    continue;
                if (Ends(action.Id))
                    break;

                Waited waits = WaitsOf(block, action, script, depth);
                bool leaves = MayLeave(block, false, depth);

                if (waits == Waited.Yes && (someLeft || leaves))
                    waits = Waited.Maybe;
                result = Then(result, waits);
                someLeft |= leaves;
            }

            return result;
        }

        private Waited WaitsOf(ZBlockDef block, ZActionDef action, ZScriptDef script, int depth)
        {
            switch (action.Id)
            {
                case ZFlow.Background:
                case ZFlow.After:
                case ZFlow.Every:
                    return Waited.No;
                case ZFlow.Call:
                    return WaitsOfRoutine(FindRoutine(block.Arg("Function")?.Value?.Trim(), script));
                case ZFlow.WaitUntil:
                    return Waited.Yes;
            }

            if (action.Waits)
                return Waited.Yes;
            if (!action.HasBody && !action.HasElse || depth >= MaxNesting)
                return Waited.No;

            switch (action.Id)
            {
                case ZFlow.Group:
                    return WaitsIn(block.Body, script, depth + 1);

                case ZFlow.Switch:
                    return Options(block, ZFlow.Case).Aggregate(WaitsIn(block.Else, script, depth + 1), (all, x) => Either(all, WaitsIn(x.Body, script, depth + 2)));
                case ZFlow.Random:
                    List<Waited> options = Options(block, ZFlow.RandomCase).Select(x => WaitsIn(x.Body, script, depth + 2)).ToList();
                    return options.Count == 0 ? Waited.No : options.Aggregate(Either);
            }

            Waited body = WaitsIn(block.Body, script, depth + 1);

            if (IsLoop(action.Id) || !action.HasElse)
                return body == Waited.No ? Waited.No : Waited.Maybe;
            return Either(body, WaitsIn(block.Else, script, depth + 1));
        }

        private static IEnumerable<ZBlockDef> Options(ZBlockDef block, string type) => block.Body.Where(x => x != null && !x.Disabled && ZNames.Same(x.Type, type));

        private bool MayLeave(ZBlockDef block, bool inLoop, int depth)
        {
            string id = _catalog.FindAction(block.Type)?.Id;
            if (id == ZFlow.Stop || id == ZFlow.Return)
                return true;
            if (id == ZFlow.Break || id == ZFlow.Continue)
                return !inLoop;
            if (id == ZFlow.Background || id == ZFlow.After || id == ZFlow.Every || depth >= MaxNesting)
                return false;

            inLoop |= IsLoop(id);
            return block.Body.Concat(block.Else).Any(x => x != null && !x.Disabled && MayLeave(x, inLoop, depth + 1));
        }

        private static bool IsLoop(string id) => id == ZFlow.Repeat || id == ZFlow.While || id == ZFlow.ForEach || id == ZFlow.ForEachPlayer;

        private static bool Ends(string id) => id == ZFlow.Stop || id == ZFlow.Return || id == ZFlow.Break || id == ZFlow.Continue;

        private static Waited Then(Waited first, Waited second) => first > second ? first : second;

        private static Waited Either(Waited one, Waited other) => one == other ? one : Waited.Maybe;

        private void CompileRoutines(List<ZRoutineDef> definitions, Dictionary<string, ZRoutineCode> target, ZScope scope, ZScriptCode script, ZPlace parent)
        {
            List<KeyValuePair<ZRoutineCode, ZPlace>> bodies = new List<KeyValuePair<ZRoutineCode, ZPlace>>();
            foreach (ZRoutineDef routine in definitions)
            {
                ZPlace place = new ZPlace
                {
                    Script = script?.Def.Id,
                    Trigger = routine.Id,
                    Label = (parent != null ? parent.Label + " › " : string.Empty) + ZText.Pick("Function ", "Fonksiyon ") + routine.Name,
                };
                if (string.IsNullOrWhiteSpace(routine.Name))
                {
                    Diagnostics.Error(place, "A function has no name.", "Bir fonksiyonun adı yok.");
                    continue;
                }

                if (target.ContainsKey(routine.Name))
                {
                    Diagnostics.Error(place, ZText.F("There are two functions called '{0}'.", routine.Name), ZText.FTr("'{0}' adında iki fonksiyon var.", routine.Name));
                    continue;
                }

                ZRoutineCode code = new ZRoutineCode { Def = routine };
                target[routine.Name] = code;
                bodies.Add(new KeyValuePair<ZRoutineCode, ZPlace>(code, place));
            }

            foreach (KeyValuePair<ZRoutineCode, ZPlace> pair in bodies)
            {
                int before = Diagnostics.Errors;
                ZRoutineDef routine = pair.Key.Def;
                ZType returns = null;
                if (!string.IsNullOrWhiteSpace(routine.Returns))
                    returns = CheckType(ZType.Parse(routine.Returns), pair.Value.With("Returns", ZText.Pick("Result type", "Sonuç türü")));

                ZScope flat = new ZScope(scope) { Function = true };
                foreach (ZFieldDef input in routine.Inputs)
                {
                    if (!ZNames.IsIdentifier(input.Name) || ZParser.IsReserved(input.Name) || ZNames.Same(input.Name, ThisSymbol) || flat.HasOwn(input.Name))
                        Diagnostics.Error(pair.Value, ZText.F("'{0}' cannot be the name of an input.", input.Name), ZText.FTr("'{0}' girdi ismi olamaz.", input.Name));
                    else
                        flat.DeclareLocal(input.Name, CheckType(InputType(input.Type), pair.Value.With(input.Name, input.Name)));
                }

                _looking = _wantedTrigger != null && routine.Id == _wantedTrigger && (script == null || script.Def.Id == _wantedScript);
                if (_looking)
                    _foundTriggerScope = flat.Snapshot();

                Context context = new Context { Scope = flat, Flat = flat, Script = script, Routine = routine, Returns = returns, Waited = Waited.Maybe };
                CompileBlocks(routine.Blocks, pair.Key.Blocks, context, pair.Value, string.Empty);
                pair.Key.Broken = Diagnostics.Errors > before;
                _looking = false;
            }
        }

        private void CompileScript(ZScriptDef script)
        {
            ZScriptCode code = new ZScriptCode { Def = script };
            _program.Scripts.Add(code);
            ZPlace place = new ZPlace { Script = script.Id, Label = string.IsNullOrEmpty(script.Name) ? ZText.Pick("Script", "Script") : script.Name };

            ZScope scope = new ZScope(_root);
            if (script.Object != null)
            {
                scope.Declare(new ZSymbol
                {
                    Name = ThisSymbol, Type = ZType.SceneObject, Kind = ZSymbolKind.Local,
                    Help = new ZText("The object this script sits on.", "Bu scriptin üzerinde durduğu obje."),
                });
            }

            DeclareVariables(script.Variables, scope, place, true);
            scope.Elsewhere = new HashSet<string>(_bundle.Scripts.Where(x => !ReferenceEquals(x, script)).SelectMany(x => x.Variables).Select(x => x.Name).Where(x => !string.IsNullOrEmpty(x)), ZNames.Comparer);
            CompileRoutines(script.Functions, code.Routines, scope, code, place);

            foreach (ZTriggerDef trigger in script.Triggers)
                CompileTrigger(code, trigger, scope, place);
        }

        private void CompileTrigger(ZScriptCode script, ZTriggerDef trigger, ZScope scriptScope, ZPlace parent)
        {
            int before = Diagnostics.Errors;
            ZTriggerCode code = new ZTriggerCode { Def = trigger };
            script.Triggers.Add(code);

            ZEventDef ev = _catalog.FindEvent(trigger.Event);
            string title = !string.IsNullOrEmpty(trigger.Name) ? trigger.Name : ev?.Title?.ToString() ?? trigger.Event;
            ZPlace place = new ZPlace { Script = script.Def.Id, Trigger = trigger.Id, Label = parent.Label + " › " + title };
            code.Place = place;
            code.Event = ev;

            if (ev == null)
            {
                string close = ZNames.Closest(trigger.Event, _catalog.Events.Select(x => x.Id));
                Diagnostics.Error(place, ZText.F("There is no event called '{0}'.", trigger.Event), ZText.FTr("'{0}' adında bir olay yok.", trigger.Event), 0, 0, close);
                code.Broken = true;
                return;
            }

            CheckOwner(script.Def, ev, place);

            WarnUnknownArgs(trigger.Args, ev.Params, place);
            code.Args = new ZNode[ev.Params.Count];
            for (int i = 0; i < ev.Params.Count; i++)
                code.Args[i] = CompileArg(ev.Params[i], Find(trigger.Args, ev.Params[i].Name), scriptScope, place);

            ZScope events = new ZScope(scriptScope);
            foreach (ZValueDef value in ev.Values)
                events.Declare(new ZSymbol { Name = value.Name, Type = value.ValueType, Kind = ZSymbolKind.Event, Writable = value.Writable, Definition = value, Help = value.Help });
            DeclareCommandInputs(script.Def, ev, trigger, events);

            ZScope flat = new ZScope(events);
            bool wanted = _wantedTrigger != null && _wantedScript == script.Def.Id && _wantedTrigger == trigger.Id;
            if (wanted)
                _foundTriggerScope = events;

            for (int i = 0; i < trigger.Conditions.Count; i++)
            {
                string text = trigger.Conditions[i];
                if (string.IsNullOrWhiteSpace(text))
                    continue;
                ZPlace own = place.With("condition:" + i, ZText.Pick("Condition ", "Koşul ") + (i + 1));
                ZNode condition = new ZBinder(_catalog, events, Diagnostics, own).Expression(text, ZType.Bool);
                if (condition != null)
                    code.Conditions.Add(condition);
            }

            if (trigger.CooldownPerPlayer && trigger.Cooldown > 0f && events.Find(ZBinder.PlayerSymbol) == null)
            {
                Diagnostics.Warn(place, "This event has no player, so the cooldown is shared by everyone.",
                    "Bu olayda oyuncu yok, bekleme süresi herkes için ortak sayılır.");
            }

            _looking = wanted;
            Context context = new Context { Scope = flat, Flat = flat, Script = script, Event = ev };
            CompileBlocks(trigger.Blocks, code.Blocks, context, place, string.Empty);
            code.Broken = Diagnostics.Errors > before;
            _looking = false;
        }

        private void WarnUnknownArgs(Dictionary<string, ZArg> args, List<ZParamDef> parameters, ZPlace place, string prefix = null)
        {
            if (args == null)
                return;

            foreach (KeyValuePair<string, ZArg> pair in args)
            {
                if (pair.Value == null || pair.Value.IsEmpty || prefix != null && pair.Key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                    || parameters.Any(x => ZNames.Same(x.Name, pair.Key)))
                    continue;

                string close = ZNames.Closest(pair.Key, parameters.Select(x => x.Name));
                Diagnostics.Warn(place, ZText.F("There is no setting called '{0}' here, so it is ignored.{1}", pair.Key, close == null ? string.Empty : ZText.F(" Did you mean '{0}'?", close)),
                    ZText.FTr("Burada '{0}' adında bir ayar yok, yok sayılıyor.{1}", pair.Key, close == null ? string.Empty : ZText.FTr(" '{0}' mi demek istedin?", close)));
            }
        }

        private static ZArg Find(Dictionary<string, ZArg> args, string name)
        {
            if (args == null)
                return null;
            if (args.TryGetValue(name, out ZArg exact))
                return exact;
            foreach (KeyValuePair<string, ZArg> pair in args)
                if (ZNames.Same(pair.Key, name))
                    return pair.Value;
            return null;
        }

        private void CheckOwner(ZScriptDef script, ZEventDef ev, ZPlace place)
        {
            if (string.IsNullOrEmpty(ev.Owner))
                return;

            if (ev.Owner == "object")
            {
                if (script.Object == null)
                {
                    Diagnostics.Error(place, "This event is about the object the script sits on, but the script is not on a schematic object.",
                        "Bu olay scriptin üzerinde durduğu objeyle ilgili, ama script bir schematic objesinde değil.");
                }

                return;
            }

            bool beside = script.Owners.Any(x => x != null && x.StartsWith(ev.Owner + ":", StringComparison.OrdinalIgnoreCase));
            bool chosen = ev.Params.Any(x => ZNames.Same(x.Picker, ev.Owner) || ZNames.Same(x.Picker, "custom" + ev.Owner));
            if (!beside && !chosen)
            {
                ZText what = OwnerWord(ev.Owner);
                Diagnostics.Error(place, ZText.F("Put the script on the same object as the {0} it is about.", what),
                    ZText.FTr("Scripti, ilgili olduğu bileşenle ({0}) aynı objeye koy.", what));
            }
        }

        private static ZText OwnerWord(string owner)
        {
            switch (owner)
            {
                case "item": return new ZText("item", "eşya");
                case "role": return new ZText("role", "rol");
                case "command": return new ZText("command", "komut");
                case "menu": return new ZText("menu", "menü");
                case "zone": return new ZText("zone", "bölge");
                case "npc": return new ZText("NPC", "NPC");
                default: return new ZText(owner, owner);
            }
        }

        private void DeclareCommandInputs(ZScriptDef script, ZEventDef ev, ZTriggerDef trigger, ZScope scope)
        {
            if (ev.Owner != "command")
                return;

            string id = Find(trigger.Args, "Command")?.Value;
            if (string.IsNullOrEmpty(id))
                id = script.Owners.Where(x => x != null && x.StartsWith("command:", StringComparison.OrdinalIgnoreCase)).Select(x => x.Substring(8)).FirstOrDefault();

            ZCommandDef command = _bundle.Commands.FirstOrDefault(x => ZNames.Same(x.Id, id));
            if (command == null)
                return;

            foreach (ZFieldDef input in command.Inputs)
            {
                if (!ZNames.IsIdentifier(input.Name) || scope.HasOwn(input.Name))
                    continue;
                scope.Declare(new ZSymbol
                {
                    Name = input.Name, Type = Known(InputType(input.Type)) ?? ZType.Any, Kind = ZSymbolKind.Event, Definition = input,
                    Help = new ZText(string.IsNullOrEmpty(input.Description) ? "Typed by the player." : input.Description, string.IsNullOrEmpty(input.Description) ? "Oyuncunun yazdığı." : input.Description),
                });
            }
        }

        private void CompileBlocks(List<ZBlockDef> definitions, List<ZBlockCode> target, Context context, ZPlace parent, string path)
        {
            if (definitions == null)
                return;

            bool ended = false;
            Waited entry = context.Waited;
            for (int i = 0; i < definitions.Count; i++)
            {
                ZBlockDef block = definitions[i];
                if (block == null)
                    continue;

                string number = path + (i + 1);

                if (block.Disabled && !(_looking && Holds(block, _wantedBlock)))
                    continue;

                if (context.Alternatives)
                    context.Waited = entry;

                ZActionDef action = _catalog.FindAction(block.Type);
                ZPlace place = new ZPlace
                {
                    Script = parent.Script,
                    Trigger = parent.Trigger,
                    Block = block.Id,
                    Label = TriggerLabel(parent) + " › " + ZText.Pick("block ", "blok ") + number + " (" + (action?.Title?.ToString() ?? block.Type) + ")",
                };

                if (_looking && _wantedBlock != null && block.Id == _wantedBlock)
                    _foundScope = context.Scope.Snapshot();

                if (action == null)
                {
                    string close = ZNames.Closest(block.Type, _catalog.Actions.Select(x => x.Id));
                    Diagnostics.Error(place, ZText.F("This block does not exist in the installed ZAMERT: '{0}'.", block.Type),
                        ZText.FTr("Bu blok kurulu ZAMERT sürümünde yok: '{0}'.", block.Type), 0, 0, close);
                    KeepStoreName(block, context);
                    continue;
                }

                if (ended && action.Id != ZFlow.Comment)
                {
                    Diagnostics.Warn(place, "Nothing from here on ever runs, because the block above ends the list.",
                        "Üstteki blok listeyi bitirdiği için buradan sonrası hiç çalışmaz.");
                    ended = false;
                }

                ZBlockCode code = CompileBlock(block, action, context, place, number);
                if (block.Disabled)
                    continue;

                target.Add(code);
                if (action.Id != ZFlow.Comment)
                    ended = Ends(action.Id);
            }
        }

        private static bool Holds(ZBlockDef block, string id)
        {
            if (id == null)
                return false;

            Stack<ZBlockDef> pending = new Stack<ZBlockDef>();
            pending.Push(block);
            while (pending.Count > 0)
            {
                ZBlockDef next = pending.Pop();
                if (next.Id == id)
                    return true;
                foreach (ZBlockDef child in next.Body.Concat(next.Else))
                    pending.Push(child);
            }

            return false;
        }

        private static void KeepStoreName(ZBlockDef block, Context context)
        {
            string store = block.Store?.Trim();
            if (ZNames.IsIdentifier(store) && !ZParser.IsReserved(store) && context.Scope.Find(store) == null)
                context.Flat.DeclareLocal(store, ZType.Any);
        }

        private static string TriggerLabel(ZPlace place)
        {
            int cut = place.Block != null && place.Label != null ? place.Label.LastIndexOf(" › ", StringComparison.Ordinal) : -1;
            return cut > 0 ? place.Label.Substring(0, cut) : place.Label;
        }

        private ZBlockCode CompileBlock(ZBlockDef block, ZActionDef action, Context context, ZPlace place, string number)
        {
            ZBlockCode code = new ZBlockCode { Def = block, Action = action, Place = place };
            CheckPlacement(action, context, place);
            WarnUnknownArgs(block.Args, action.Params, place, action.Id == ZFlow.Call || action.Id == ZFlow.ApiCall ? ZFlow.InputPrefix : null);

            switch (action.Id)
            {
                case ZFlow.Set:
                    CompileSet(code, context);
                    break;
                case ZFlow.Add:
                    CompileAdd(code, context);
                    break;
                case ZFlow.Comment:
                    code.Args = new ZNode[action.Params.Count];
                    break;
                case ZFlow.Group:
                    code.Args = action.Params.Select(x => (ZNode)new ZTemplate { Type = ZType.Text, Parts = { new ZTemplatePart { Text = block.Arg(x.Name)?.Value ?? string.Empty } } }).ToArray();
                    break;
                default:
                    CompileArgs(code, context);
                    break;
            }

            WarnAfterWait(code, context);

            if (action.Id == ZFlow.Call)
                CompileCall(code, context);
            else if (action.Id == ZFlow.ApiCall)
                CompileApiCall(code, context);

            CompileChildren(code, context, place, number);
            context.Waited = Then(context.Waited, WaitsOf(block, action, context.Script?.Def, context.Depth));

            if (!string.IsNullOrWhiteSpace(block.Store))
                CompileStore(code, context);
            return code;
        }

        private void CompileArgs(ZBlockCode code, Context context)
        {
            ZActionDef action = code.Action;
            bool list = action.Id == ZFlow.ListAdd || action.Id == ZFlow.ListRemove || action.Id == ZFlow.ListClear;
            ZType element = null;
            code.Args = new ZNode[action.Params.Count];
            for (int i = 0; i < action.Params.Count; i++)
            {
                ZParamDef param = action.Params[i];
                ZArg arg = code.Def.Arg(param.Name);
                ZType wanted = null;
                if (action.Id == ZFlow.Case && context.SwitchType != null)
                    wanted = CaseType(arg, context.SwitchType);
                else if (action.Id == ZFlow.Return && context.Returns != null && !context.Returns.IsAny)
                    wanted = context.Returns;
                else if (list && i == 1)
                    wanted = element;

                code.Args[i] = CompileArg(param, arg, context.Scope, code.Place, wanted);
                if (list && i == 0)
                    element = ElementOf(code.Args[0], code.Place);
            }
        }

        private ZType ElementOf(ZNode list, ZPlace place)
        {
            if (list == null || list.Type.IsAny)
                return null;
            if (list.Type.IsList)
                return list.Type.Element;
            Diagnostics.Error(place.With("List", ZText.Pick("List variable", "Liste değişkeni")), "This is not a list.", "Bu bir liste değil.", list.Start, list.Length);
            return null;
        }

        private static ZType CaseType(ZArg arg, ZType type)
        {
            return arg?.Value != null && arg.Value.TrimStart().StartsWith("[", StringComparison.Ordinal) ? ZType.List(type) : type;
        }

        private void CheckPlacement(ZActionDef action, Context context, ZPlace place)
        {
            if (action.ParentTypes != null && action.ParentTypes.Count > 0 && !action.ParentTypes.Any(x => ZNames.Same(x, context.Parent)))
            {
                ZText title = action.Title ?? new ZText(action.Id, action.Id);
                ZText parent = TitleOf(action.ParentTypes[0]);
                Diagnostics.Error(place, ZText.F("The '{0}' block only works directly inside {1}.", title, parent),
                    ZText.FTr("'{0}' bloğu sadece {1} bloğunun hemen içinde çalışır.", title, parent));
            }

            switch (action.Id)
            {
                case ZFlow.Break:
                case ZFlow.Continue:
                    if (context.Loops == 0)
                        Diagnostics.Error(place, "This only works inside a loop.", "Bu sadece bir döngünün içinde çalışır.");
                    break;
                case ZFlow.Return:
                    if (context.Routine == null)
                        Diagnostics.Error(place, "Only a function can give back a result. Use Stop here.", "Sadece fonksiyonlar sonuç döndürebilir. Burada dur kullan.");
                    else if (context.Aside)
                    {
                        Diagnostics.Warn(place, "A result given back from inside Do at the same time, Do later or Do again and again is ignored.",
                            "Aynı anda yap, Sonra yap ya da Belirli aralıkla yap içinden döndürülen sonuç yok sayılır.");
                    }

                    break;
                case ZFlow.Cancel:
                case ZFlow.Allow:
                    if (context.Event == null)
                        Diagnostics.Error(place, "A function does not know the event. Cancel it in the event itself.", "Fonksiyon olayı bilmez. İptali olayın kendisinde yap.");
                    else if (!context.Event.Cancellable)
                        Diagnostics.Error(place, "This event has already happened, so it cannot be cancelled. Look for the version ending in -ing.",
                            "Bu olay çoktan oldu, iptal edilemez. Aynı olayın 'olurken' halini seç.");
                    break;
            }
        }

        private void WarnAfterWait(ZBlockCode code, Context context)
        {
            string id = code.Action.Id;
            bool writes = id == ZFlow.Set || id == ZFlow.Add || id == ZFlow.ListAdd || id == ZFlow.ListRemove || id == ZFlow.ListClear;
            if (code.Action.NeedsEvent || writes && code.Args.Length > 0 && IsEventValue(code.Args[0]))
                ReportTooLate(code.Place, context);
        }

        private static bool IsEventValue(ZNode node) => node is ZName name && name.Symbol != null && name.Symbol.Kind == ZSymbolKind.Event;

        private void ReportTooLate(ZPlace place, Context context)
        {
            if (context.Event == null || context.Waited == Waited.No)
                return;

            const string en = "The event is over after waiting, so this has no effect any more. Move it before the first wait.";
            const string tr = "Bekledikten sonra olay bitmiş olur, bunun etkisi kalmaz. İlk beklemeden önceye taşı.";
            if (context.Waited == Waited.Yes)
                Diagnostics.Error(place, en, tr);
            else
                Diagnostics.Warn(place, en, tr);
        }

        private void CompileSet(ZBlockCode code, Context context)
        {
            ZParamDef targetParam = code.Action.Params[0];
            ZParamDef valueParam = code.Action.Params[1];
            ZArg targetArg = code.Def.Arg(targetParam.Name);
            ZArg valueArg = code.Def.Arg(valueParam.Name);
            code.Args = new ZNode[2];

            if (targetArg == null || string.IsNullOrWhiteSpace(targetArg.Value))
            {
                Diagnostics.Error(code.Place.With(targetParam.Name, targetParam.Title()), "Choose what to change.", "Neyin değişeceğini seç.");
                return;
            }

            ZNode target = new ZBinder(_catalog, context.Scope, Diagnostics, code.Place.With(targetParam.Name, targetParam.Title())).Target(targetArg.Value);
            if (target == null)
                return;

            ZName plain = target as ZName;
            bool temporary = plain != null && (plain.Symbol == null || plain.Symbol.Kind == ZSymbolKind.Local);
            ZType before = plain != null ? plain.Symbol?.Type : target.Type;
            ZNode value = temporary ? TemporaryValue(valueParam, valueArg, before, context.Scope, code.Place) : CompileArg(valueParam, valueArg, context.Scope, code.Place, target.Type);

            if (temporary)
                Retype(plain, value?.Type ?? ZType.Any, context);
            if (value != null)
                WarnComparison(value, target, before, valueArg, code.Place.With(valueParam.Name, valueParam.Title()));

            code.Args[0] = target;
            code.Args[1] = value;
        }

        private void Retype(ZName name, ZType type, Context context)
        {
            if (name.Symbol == null || context.Aside && context.Flat.Parent?.Find(name.Name) == name.Symbol)
                name.Symbol = context.Flat.DeclareLocal(name.Name, type);
            else
                name.Symbol.Type = type;
            name.Type = type;
        }

        private ZNode TemporaryValue(ZParamDef param, ZArg arg, ZType before, ZScope scope, ZPlace place)
        {
            if (before != null && before.IsEnum && arg?.Object == null
                && new ZBinder(_catalog, scope, new ZDiagnostics(), place).Expression(arg?.Value, before) != null)
                return CompileArg(param, arg, scope, place, before);

            return CompileArg(param, arg, scope, place);
        }

        private void WarnComparison(ZNode value, ZNode target, ZType before, ZArg arg, ZPlace place)
        {
            if (!(value is ZBinary comparison) || comparison.Operator != "==" || before == null || before.Kind == ZKind.Bool || !SameThing(comparison.Left, target))
                return;

            string text = arg?.Value ?? string.Empty;
            string name = Written(text, comparison.Left);
            string wanted = Written(text, comparison.Right);
            Diagnostics.Warn(place, ZText.F("This asks whether {0} is {1}; it does not change {0}. To set it, write just {1}.", ZNames.Short(name), ZNames.Short(wanted)),
                ZText.FTr("Bu, {0} değeri {1} mi diye sorar, onu değiştirmez. Değiştirmek için sadece {1} yaz.", ZNames.Short(name), ZNames.Short(wanted)), 0, text.Length, wanted);
        }

        private static string Written(string text, ZNode node)
        {
            return node.Start >= 0 && node.Start + node.Length <= text.Length ? text.Substring(node.Start, node.Length) : "…";
        }

        private static bool SameThing(ZNode one, ZNode other)
        {
            switch (one)
            {
                case ZName name: return other is ZName second && ZNames.Same(name.Name, second.Name);
                case ZMember member: return other is ZMember property && ZNames.Same(member.Name, property.Name) && SameThing(member.Target, property.Target);
                case ZIndex index: return other is ZIndex element && SameThing(index.Target, element.Target) && SameThing(index.Key, element.Key);
                case ZLiteral literal: return other is ZLiteral value && Equals(literal.Value, value.Value);
                default: return false;
            }
        }

        private void CompileAdd(ZBlockCode code, Context context)
        {
            ZParamDef targetParam = code.Action.Params[0];
            ZParamDef amountParam = code.Action.Params[1];
            ZArg targetArg = code.Def.Arg(targetParam.Name);
            code.Args = new ZNode[2];

            ZNode target = CompileArg(targetParam, targetArg, context.Scope, code.Place);
            code.Args[0] = target;

            ZType amount = ZType.Number;
            if (target != null)
            {
                ZPlace place = code.Place.With(targetParam.Name, targetParam.Title());
                string name = ZNames.Short(Written(targetArg?.Value ?? string.Empty, target));
                switch (target.Type.Kind)
                {
                    case ZKind.Number:
                        break;
                    case ZKind.Vector:
                        amount = ZType.Vector;
                        break;
                    case ZKind.Any:
                        amount = ZType.Any;
                        break;
                    case ZKind.Text:
                        Diagnostics.Warn(place, ZText.F("'{0}' is a text. Adding counts it as a number, so any words in it are lost. To join texts use Set a value.", name),
                            ZText.FTr("'{0}' bir yazı. Ekleme onu sayı sayar, içindeki kelimeler kaybolur. Yazıları birleştirmek için Değer ata kullan.", name), target.Start, target.Length);
                        break;
                    case ZKind.List:
                        Diagnostics.Error(place, ZText.F("'{0}' is a list, and adding a number would replace it. Use Add to a list.", name),
                            ZText.FTr("'{0}' bir liste, sayı eklemek listenin yerine sayı koyar. Listeye ekle bloğunu kullan.", name), target.Start, target.Length);
                        return;
                    default:
                        Diagnostics.Error(place, "Only numbers and positions can be added to.", "Sadece sayılara ve konumlara ekleme yapılabilir.", target.Start, target.Length);
                        return;
                }
            }

            code.Args[1] = CompileArg(amountParam, code.Def.Arg(amountParam.Name), context.Scope, code.Place, amount);
        }

        private void CompileStore(ZBlockCode code, Context context)
        {
            ZPlace place = code.Place.With("Store", ZText.Pick("Store result in", "Sonucu kaydet"));
            string returns = code.Routine != null ? code.Routine.Def.Returns : code.Function != null ? code.Function.Returns : code.Action.Returns;
            if (string.IsNullOrEmpty(returns) && code.Routine == null)
            {
                Diagnostics.Warn(place, "This block has no result to store.", "Bu bloğun kaydedilecek bir sonucu yok.");
                return;
            }

            ZType written = ZType.Parse(returns);
            ZType type = Known(written) ?? (code.Routine != null ? ZType.Any : written);
            ZNode target = new ZBinder(_catalog, context.Scope, Diagnostics, place).Target(code.Def.Store.Trim());
            if (target == null)
                return;

            if (target is ZName name && (name.Symbol == null || name.Symbol.Kind == ZSymbolKind.Local))
                Retype(name, type, context);
            else if (!_catalog.CanConvert(type, target.Type))
                Diagnostics.Error(place, "The result does not fit the type of that variable.", "Sonuç o değişkenin tipine uymuyor.");

            code.Store = target;
            if (IsEventValue(target))
                ReportTooLate(place, context);
        }

        private void CompileCall(ZBlockCode code, Context context)
        {
            string name = code.Args.Length > 0 && code.Args[0] is ZTemplate template && template.IsPlain ? template.PlainText() : null;
            ZPlace place = code.Place.With("Function", ZText.Pick("Function", "Fonksiyon"));
            if (string.IsNullOrEmpty(name))
            {
                if (code.Args.Length > 0 && code.Args[0] != null)
                    Diagnostics.Error(place, "Choose the function from the list.", "Fonksiyonu listeden seç.");
                return;
            }

            ZRoutineCode routine = null;
            if (context.Script != null)
                context.Script.Routines.TryGetValue(name, out routine);
            if (routine == null && !_program.Routines.TryGetValue(name, out routine))
            {
                IEnumerable<string> known = _program.Routines.Keys;
                if (context.Script != null)
                    known = known.Concat(context.Script.Routines.Keys);
                Missing(place, "function", "fonksiyon", name, known);
                return;
            }

            code.Routine = routine;
            code.Inputs = new Dictionary<string, ZNode>(ZNames.Comparer);
            foreach (ZFieldDef input in routine.Def.Inputs)
            {
                if (string.IsNullOrEmpty(input.Name))
                    continue;

                ZParamDef param = new ZParamDef
                {
                    Name = ZFlow.InputPrefix + input.Name, Label = new ZText(input.Name, input.Name), Type = (Known(InputType(input.Type)) ?? ZType.Any).ToString(),
                    Default = string.IsNullOrEmpty(input.Default) ? null : input.Default, Optional = input.Optional,
                };
                ZArg arg = code.Def.Arg(param.Name);

                if ((arg == null || arg.IsEmpty) && param.Default == null && context.Scope.Find(input.Name) != null && ZNames.Same(input.Name, ZBinder.PlayerSymbol))
                    param.Default = ZBinder.PlayerSymbol;
                code.Inputs[input.Name] = CompileArg(param, arg, context.Scope, code.Place);
            }
        }

        private void CompileApiCall(ZBlockCode code, Context context)
        {
            string path = code.Args[0] is ZTemplate template && template.IsPlain ? template.PlainText() : null;
            if (string.IsNullOrEmpty(path))
                return;

            ZPlace place = code.Place.With("Method", ZText.Pick("Method", "Metot"));
            ZFunctionDef function = _catalog.FindCall(path, out ZTypeDef owner);
            if (function == null)
            {
                Missing(place, "method", "metot", path, owner != null ? owner.Calls.Select(x => owner.Name + "." + x.Name) : _catalog.Types.Select(x => x.Name));
                return;
            }

            code.Function = function;
            if (!function.Static)
            {
                if (code.Args[1] == null)
                    Diagnostics.Error(code.Place.With("On", ZText.Pick("On what", "Neyin üzerinde")), ZText.F("Choose the {0} it is called on.", owner.Name),
                        ZText.FTr("Hangi {0} üzerinde çalışacağını seç.", owner.Name));
                else if (!_catalog.CanConvert(code.Args[1].Type, ZType.Object(owner.Name)))
                    Diagnostics.Error(code.Place.With("On", ZText.Pick("On what", "Neyin üzerinde")), ZText.F("This must be a {0}.", owner.Name),
                        ZText.FTr("Bu bir {0} olmalı.", owner.Name));
            }

            code.Inputs = new Dictionary<string, ZNode>(ZNames.Comparer);
            foreach (ZParamDef input in function.Params)
            {
                ZParamDef param = new ZParamDef { Name = ZFlow.InputPrefix + input.Name, Label = new ZText(ZNames.Humanize(input.Name)), Type = input.Type, Default = input.Default, Optional = input.Optional };
                code.Inputs[input.Name] = CompileArg(param, code.Def.Arg(param.Name), context.Scope, code.Place);
            }
        }

        private void CompileChildren(ZBlockCode code, Context context, ZPlace place, string number)
        {
            ZActionDef action = code.Action;
            ZBlockDef block = code.Def;
            if (!action.HasBody && !action.HasElse)
                return;

            if ((block.Body.Count > 0 || block.Else.Count > 0) && context.Depth + 2 > MaxNesting)
            {
                Diagnostics.Error(place, "There are too many blocks inside each other here. Move some of them into a function.",
                    "Burada iç içe çok fazla blok var. Bir kısmını bir fonksiyona taşı.");
                return;
            }

            if (action.ChildTypes != null)
            {
                foreach (ZBlockDef child in block.Body)
                    if (child != null && !child.Disabled && !action.ChildTypes.Any(x => ZNames.Same(x, child.Type)) && !ZNames.Same(child.Type, ZFlow.Comment))
                        Diagnostics.Error(place, ZText.F("Only '{0}' blocks may be directly inside this one.", TitleOf(action.ChildTypes[0])),
                            ZText.FTr("Bunun hemen içinde sadece '{0}' blokları olabilir.", TitleOf(action.ChildTypes[0])));
            }

            bool loop = IsLoop(action.Id) || action.Id == ZFlow.Every;
            bool aside = action.Id == ZFlow.Background || action.Id == ZFlow.After || action.Id == ZFlow.Every;
            ZScope scope = BodyScope(code, context);

            Context body = context.Inner(scope);
            body.Parent = action.Id;
            body.Alternatives = action.Id == ZFlow.Switch || action.Id == ZFlow.Random;
            if (action.Id == ZFlow.Switch)
                body.SwitchType = code.Args.Length > 0 && code.Args[0] != null ? code.Args[0].Type : ZType.Any;
            if (loop)
                body.Loops++;
            if (aside)
            {
                body.Flat = new ZScope(scope);
                body.Scope = body.Flat;
                body.Loops = action.Id == ZFlow.Every ? 1 : 0;
                body.Aside = true;
                if (action.Id != ZFlow.Background)
                    body.Waited = Waited.Yes;
            }
            else if (loop && context.Waited == Waited.No && WaitsIn(block.Body, context.Script?.Def, context.Depth + 1) != Waited.No)
            {
                body.Waited = Waited.Maybe;
            }

            CompileBlocks(block.Body, code.Body, body, place, number + ".");

            if (!action.HasElse)
                return;

            Context otherwise = context.Inner(action.Id == ZFlow.Cooldown ? scope : null);
            otherwise.Parent = action.Id + " else";
            if (action.Id == ZFlow.WaitUntil)
                otherwise.Waited = Waited.Yes;
            CompileBlocks(block.Else, code.Else, otherwise, place, number + ".e");
        }

        private ZText TitleOf(string actionId) => _catalog.FindAction(actionId)?.Title ?? new ZText(actionId, actionId);

        private ZScope BodyScope(ZBlockCode code, Context context)
        {
            if (code.Action.BodyLocals == null || code.Action.BodyLocals.Count == 0)
                return context.Scope;

            ZScope scope = new ZScope(context.Scope);
            foreach (ZBodyLocalDef local in code.Action.BodyLocals)
            {
                string name = local.Name;
                if (!string.IsNullOrEmpty(local.NameFrom))
                {
                    int index = code.Action.Params.FindIndex(x => x.Name == local.NameFrom);
                    name = index >= 0 && index < code.Args.Length && code.Args[index] is ZLiteral literal ? literal.Value as string : null;
                }

                if (string.IsNullOrEmpty(name))
                    continue;

                ZType type = ZType.Parse(local.Type);
                if (!string.IsNullOrEmpty(local.ElementOf))
                {
                    int index = code.Action.Params.FindIndex(x => x.Name == local.ElementOf);
                    ZNode list = index >= 0 && index < code.Args.Length ? code.Args[index] : null;
                    type = list == null ? ZType.Any : list.Type.IsList ? list.Type.Element : list.Type;
                }

                scope.DeclareLocal(name, type);
            }

            return scope;
        }

        private ZNode CompileArg(ZParamDef param, ZArg arg, ZScope scope, ZPlace parent, ZType wanted = null)
        {
            ZPlace place = parent.With(param.Name, param.Title());
            ZType type = wanted ?? param.ValueType;

            if (arg?.Object != null)
            {
                ZObjectNode picked = new ZObjectNode { Object = arg.Object, Type = ZType.SceneObject };
                if (!_catalog.CanConvert(ZType.SceneObject, type) && !(type.IsObject && _catalog.FindMember(type.Name, "GameObject") != null))
                    Diagnostics.Error(place, "A map object does not fit here.", "Buraya harita objesi konamaz.");
                return picked;
            }

            string text = arg?.Value;

            if (param.Type != "text" && string.IsNullOrWhiteSpace(text))
                text = null;
            else if (param.Type == ZParamKind.LocalName || param.Type == "text" && IsName(param))
                text = text?.Trim();

            if (string.IsNullOrEmpty(text))
                text = param.Default;
            if (string.IsNullOrEmpty(text))
            {
                if (param.Type == "text" && (param.Default != null || param.Optional))
                    return param.Optional && param.Default == null ? null : new ZTemplate { Type = ZType.Text };
                if (!param.Optional)
                    Diagnostics.Error(place, "This must be filled in.", "Burası doldurulmalı.");
                return null;
            }

            ZBinder binder = new ZBinder(_catalog, scope, Diagnostics, place);
            switch (param.Type)
            {
                case ZParamKind.LocalName:
                    if (ZNames.IsIdentifier(text) && !ZParser.IsReserved(text) && !ZNames.Same(text, ThisSymbol))
                        return new ZLiteral { Value = text, Type = ZType.Text };
                    Diagnostics.Error(place, ZText.F("'{0}' cannot be a name. Use letters, digits and _, starting with a letter.", text),
                        ZText.FTr("'{0}' isim olamaz. Harfle başla; harf, rakam ve _ kullan.", text));
                    return null;
                case ZParamKind.Target:
                    ZNode target = binder.Target(text);
                    if (target is ZName name && name.Symbol == null)
                    {
                        if (scope.DeclaredElsewhere(name.Name))
                            binder.ReportElsewhere(name);
                        else
                            Diagnostics.Error(place, ZText.F("There is no variable called '{0}'. Make it with '+ variable' under VARIABLES.", name.Name),
                                ZText.FTr("'{0}' adında bir değişken yok. DEĞİŞKENLER altındaki '+ değişken' ile oluştur.", name.Name), name.Start, name.Length);
                        return null;
                    }

                    return target;
                case "text":
                    ZTemplate template = binder.Template(text);
                    if (template != null && template.IsPlain)
                        CheckPicker(param, template.PlainText(), place, scope);
                    return template;
                default:
                    ZNode node = binder.Expression(text, type);
                    CheckRange(param, node, place);
                    return node;
            }
        }

        private static bool IsName(ZParamDef param)
        {
            return param.Choices != null && param.Choices.Count > 0 || !string.IsNullOrEmpty(param.Picker) && param.Picker != "multiline";
        }

        private void CheckRange(ZParamDef param, ZNode node, ZPlace place)
        {
            if (!(node is ZLiteral literal) || !(literal.Value is double value))
                return;
            if (param.Min.HasValue && value < param.Min.Value)
                Diagnostics.Warn(place, ZText.F("The smallest useful value is {0}.", ZNames.Number(param.Min.Value)),
                    ZText.FTr("En küçük geçerli değer {0}.", ZNames.Number(param.Min.Value)));
            else if (param.Max.HasValue && value > param.Max.Value)
                Diagnostics.Warn(place, ZText.F("The biggest useful value is {0}.", ZNames.Number(param.Max.Value)),
                    ZText.FTr("En büyük geçerli değer {0}.", ZNames.Number(param.Max.Value)));
        }

        private void CheckPicker(ZParamDef param, string text, ZPlace place, ZScope scope)
        {
            if (param.Choices != null && param.Choices.Count > 0)
            {
                if (!param.Choices.Any(x => ZNames.Same(x.Value, text)))
                    Missing(place, "choice", "seçenek", text, param.Choices.Select(x => x.Value));
                return;
            }

            if (string.IsNullOrEmpty(param.Picker) || string.IsNullOrEmpty(text))
                return;

            switch (param.Picker)
            {
                case "anyitem":
                    CheckItem(text, place);
                    break;
                case "customitem":
                    RequireShared(place, "custom item", "özel eşya", text, _bundle.Items.Select(x => x.Id), _known.Items);
                    break;
                case "customrole":
                    RequireShared(place, "custom role", "özel rol", text, _bundle.Roles.Select(x => x.Id), _known.Roles);
                    break;
                case "zone":
                    RequireShared(place, "zone", "bölge", text, _bundle.Zones.Select(x => x.Id), _known.Zones);
                    break;
                case "loot":
                    RequireShared(place, "loot table", "ganimet tablosu", text, _bundle.Loot.Select(x => x.Id), _known.Loot);
                    break;
                case "npc":
                    RequireShared(place, "NPC", "NPC", text, _bundle.Npcs.Select(x => x.Id), _known.Npcs);
                    break;
                case "command":
                    RequireOwn(place, "command", "komut", text, _bundle.Commands.Select(x => x.Id));
                    break;
                case "menu":
                    RequireOwn(place, "menu", "menü", text, _bundle.Menus.Select(x => x.Id));
                    break;
                case "menuentry":
                    RequireOwn(place, "menu entry", "menü öğesi", text, _bundle.Menus.SelectMany(x => x.Entries).Select(x => x.Id));
                    break;
                case "point":
                    RequireOwn(place, "point", "nokta", text, _bundle.Points.Select(x => x.Id));
                    break;
                case "hud":
                    RequireOwn(place, "HUD", "HUD", text, _bundle.Huds.Select(x => x.Id));
                    break;
                case "variable":
                    List<string> variables = scope.Visible().Where(x => x.Kind == ZSymbolKind.Variable).Select(x => x.Name).ToList();
                    if (!variables.Any(x => ZNames.Same(x, text)))
                        Missing(place, "variable", "değişken", text, variables, true);
                    break;
                default:
                    if (param.Picker.StartsWith("list:", StringComparison.Ordinal))
                        RequireList(param.Picker.Substring(5), text, place);
                    break;
            }
        }

        private void RequireShared(ZPlace place, string en, string tr, string text, IEnumerable<string> own, HashSet<string> others)
        {
            List<string> names = own.Where(x => !string.IsNullOrEmpty(x)).ToList();
            if (!names.Any(x => ZNames.Same(x, text)) && !others.Contains(text))
                Missing(place, en, tr, text, names.Concat(others), true);
        }

        private void RequireOwn(ZPlace place, string en, string tr, string text, IEnumerable<string> known)
        {
            List<string> names = known.Where(x => !string.IsNullOrEmpty(x)).ToList();
            if (!names.Any(x => ZNames.Same(x, text)))
                Missing(place, en, tr, text, names);
        }
    }
}
