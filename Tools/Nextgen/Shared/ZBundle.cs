using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace ZamertNext
{
    public sealed class ZBundle
    {
        public const int CurrentFormat = 1;
        public const string SchematicKind = "schematic";
        public const string PackageKind = "package";
        public const string SchematicSuffix = "-Nextgen.json";

        [JsonProperty(Order = -10)] public int Format { get; set; }
        public string Kind { get; set; } = SchematicKind;
        public string Name { get; set; }
        public string Author { get; set; }
        public string Version { get; set; }
        public string Description { get; set; }
        public string Generator { get; set; }

        public string Source { get; set; }

        public List<ZSettingDef> Settings { get; set; } = new List<ZSettingDef>();

        public List<ZVariableDef> Variables { get; set; } = new List<ZVariableDef>();
        public List<ZRoutineDef> Functions { get; set; } = new List<ZRoutineDef>();
        public List<ZScriptDef> Scripts { get; set; } = new List<ZScriptDef>();
        public List<ZItemDef> Items { get; set; } = new List<ZItemDef>();
        public List<ZRoleDef> Roles { get; set; } = new List<ZRoleDef>();
        public List<ZCommandDef> Commands { get; set; } = new List<ZCommandDef>();
        public List<ZMenuDef> Menus { get; set; } = new List<ZMenuDef>();
        public List<ZZoneDef> Zones { get; set; } = new List<ZZoneDef>();
        public List<ZPointDef> Points { get; set; } = new List<ZPointDef>();
        public List<ZHudDef> Huds { get; set; } = new List<ZHudDef>();
        public List<ZRecipeDef> Recipes { get; set; } = new List<ZRecipeDef>();
        public List<ZLootDef> Loot { get; set; } = new List<ZLootDef>();
        public List<ZNpcDef> Npcs { get; set; } = new List<ZNpcDef>();

        public string ToJson()
        {
            Format = CurrentFormat;
            return ZJson.Write(this);
        }

        public static ZBundle FromJson(string json)
        {
            ZBundle bundle;
            try
            {
                bundle = ZJson.Read<ZBundle>(json ?? string.Empty);
            }
            catch (Exception error) when (error.Message.Contains("MaxDepth"))
            {
                throw new FormatException(ZText.Pick("The project has too many blocks inside each other.", "Proje dosyasında iç içe çok fazla blok var."), error);
            }
            catch (Exception error)
            {
                throw new FormatException(ZText.Pick("The project file is damaged: ", "Proje dosyası bozuk: ") + error.Message, error);
            }

            if (bundle == null)
                throw new FormatException(ZText.Pick("The project file is empty.", "Proje dosyası boş."));
            if (bundle.Format > CurrentFormat)
            {
                throw new FormatException(ZText.Pick(ZText.F("The project was exported by a newer ZAMERT (format {0}, this one reads up to {1}). Update the plugin.", bundle.Format, CurrentFormat),
                    ZText.FTr("Proje dosyası daha yeni bir ZAMERT ile dışa aktarılmış (biçim {0}, bu sürüm en fazla {1} okur). Eklentiyi güncelle.", bundle.Format, CurrentFormat)));
            }

            ZRepair.Repair(bundle);
            return bundle;
        }

        [JsonIgnore] public bool IsPackage => ZNames.Same(Kind, PackageKind);
    }

    public sealed class ZObjectRef
    {
        public int Id { get; set; }

        public string Path { get; set; }

        public string Schematic { get; set; }

        [JsonIgnore] public bool IsEmpty => Id == 0 && string.IsNullOrEmpty(Path);

        public override string ToString() => string.IsNullOrEmpty(Path) ? "(root)" : Path;
    }

    public sealed class ZVec
    {
        public float X { get; set; }
        public float Y { get; set; }
        public float Z { get; set; }

        public ZVec()
        {
        }

        public ZVec(float x, float y, float z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public override bool Equals(object obj) => obj is ZVec other && other.X == X && other.Y == Y && other.Z == Z;

        public override int GetHashCode() => X.GetHashCode() ^ Y.GetHashCode() * 31 ^ Z.GetHashCode() * 397;
    }

    [JsonConverter(typeof(ZArgConverter))]
    public sealed class ZArg
    {
        public string Value { get; set; }
        public ZObjectRef Object { get; set; }

        public ZArg()
        {
        }

        public ZArg(string value)
        {
            Value = value;
        }

        public ZArg(ZObjectRef target)
        {
            Object = target;
        }

        [JsonIgnore] public bool IsEmpty => string.IsNullOrEmpty(Value) && Object == null;

        public override bool Equals(object obj) => obj is ZArg other && other.Value == Value && other.Object == Object;

        public override int GetHashCode() => Value != null ? StringComparer.Ordinal.GetHashCode(Value) : 0;

        public override string ToString() => Object != null ? "@" + Object : Value ?? string.Empty;
    }

    internal sealed class ZArgConverter : JsonConverter
    {
        public override bool CanConvert(Type objectType) => objectType == typeof(ZArg);

        public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
        {
            ZArg arg = (ZArg)value;
            if (arg.Object == null)
            {
                writer.WriteValue(arg.Value ?? string.Empty);
                return;
            }

            writer.WriteStartObject();
            if (!string.IsNullOrEmpty(arg.Value))
            {
                writer.WritePropertyName("Value");
                writer.WriteValue(arg.Value);
            }

            writer.WritePropertyName("Object");
            serializer.Serialize(writer, arg.Object);
            writer.WriteEndObject();
        }

        public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
        {
            if (reader.TokenType == JsonToken.Null)
                return null;

            JToken token = JToken.Load(reader);
            if (token is JObject obj)
            {
                JToken target = obj.GetValue("Object", StringComparison.OrdinalIgnoreCase);
                return new ZArg
                {
                    Value = (string)obj.GetValue("Value", StringComparison.OrdinalIgnoreCase),
                    Object = target == null || target.Type == JTokenType.Null ? null : target.ToObject<ZObjectRef>(serializer),
                };
            }

            return new ZArg(ZTextConverter.Written(token));
        }
    }

    internal sealed class ZTextConverter : JsonConverter
    {
        public override bool CanConvert(Type objectType) => objectType == typeof(string);

        public override bool CanWrite => false;

        public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer) => writer.WriteValue((string)value);

        public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
        {
            return reader.TokenType == JsonToken.Null ? null : Written(JToken.Load(reader));
        }

        internal static string Written(JToken token)
        {
            switch (token.Type)
            {
                case JTokenType.Boolean:
                    return (bool)token ? "true" : "false";
                case JTokenType.Integer:
                    return Convert.ToString(((JValue)token).Value, System.Globalization.CultureInfo.InvariantCulture);
                case JTokenType.Float:
                    double number = (double)token;
                    string text = number.ToString("R", System.Globalization.CultureInfo.InvariantCulture);
                    return text.IndexOf('E') < 0 ? text : number.ToString("0." + new string('#', 339), System.Globalization.CultureInfo.InvariantCulture);
                default:
                    return (string)token;
            }
        }
    }

    public sealed class ZSettingDef
    {
        public string Name { get; set; }
        public string Type { get; set; } = "text";
        [JsonConverter(typeof(ZTextConverter))] public string Default { get; set; }
        public string Description { get; set; }
    }

    public static class ZScopes
    {
        public const string Script = "script";

        public const string Project = "project";

        public const string Server = "server";
    }

    public sealed class ZVariableDef
    {
        public string Name { get; set; }
        public string Type { get; set; } = "number";
        public ZArg Default { get; set; }
        public string Scope { get; set; } = ZScopes.Project;

        public bool PerPlayer { get; set; }

        public bool Saved { get; set; }

        public string Note { get; set; }

        [JsonIgnore] private ZType _type;
        [JsonIgnore] private string _typeText;

        [JsonIgnore]
        public ZType ValueType
        {
            get
            {
                if (_type == null || _typeText != Type)
                {
                    _typeText = Type;
                    _type = ZType.Parse(Type);
                }

                return _type;
            }
        }
    }

    public sealed class ZFieldDef
    {
        public string Name { get; set; }
        public string Type { get; set; } = "any";
        public bool Optional { get; set; }
        [JsonConverter(typeof(ZTextConverter))] public string Default { get; set; }
        public string Description { get; set; }
    }

    public sealed class ZRoutineDef
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public List<ZFieldDef> Inputs { get; set; } = new List<ZFieldDef>();
        public string Returns { get; set; }
        public List<ZBlockDef> Blocks { get; set; } = new List<ZBlockDef>();
    }

    public sealed class ZScriptDef
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public bool Disabled { get; set; }

        public ZObjectRef Object { get; set; }

        public List<string> Owners { get; set; } = new List<string>();

        public List<ZVariableDef> Variables { get; set; } = new List<ZVariableDef>();
        public List<ZRoutineDef> Functions { get; set; } = new List<ZRoutineDef>();
        public List<ZTriggerDef> Triggers { get; set; } = new List<ZTriggerDef>();
    }

    public static class ZOverlap
    {
        public const string Parallel = "parallel";
        public const string Ignore = "ignore";
        public const string Restart = "restart";
    }

    public sealed class ZTriggerDef
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Event { get; set; }
        public bool Disabled { get; set; }
        public Dictionary<string, ZArg> Args { get; set; } = new Dictionary<string, ZArg>();

        public List<string> Conditions { get; set; } = new List<string>();

        public List<ZBlockDef> Blocks { get; set; } = new List<ZBlockDef>();

        public float Cooldown { get; set; }

        public bool CooldownPerPlayer { get; set; }

        public int MaxRuns { get; set; }

        public string Overlap { get; set; } = ZOverlap.Parallel;
    }

    public sealed class ZBlockDef
    {
        public string Id { get; set; }
        public string Type { get; set; }
        public bool Disabled { get; set; }
        public Dictionary<string, ZArg> Args { get; set; } = new Dictionary<string, ZArg>();

        public string Store { get; set; }

        public string Note { get; set; }
        public List<ZBlockDef> Body { get; set; } = new List<ZBlockDef>();
        public List<ZBlockDef> Else { get; set; } = new List<ZBlockDef>();

        public ZArg Arg(string name)
        {
            if (Args == null)
                return null;
            if (Args.TryGetValue(name, out ZArg exact))
                return exact;
            foreach (KeyValuePair<string, ZArg> pair in Args)
                if (ZNames.Same(pair.Key, name))
                    return pair.Value;
            return null;
        }
    }

    public sealed class ZSpawnDef
    {
        public string Where { get; set; } = "room";

        public string Target { get; set; }

        public float Chance { get; set; } = 100f;
        public int Count { get; set; } = 1;

        public ZVec Offset { get; set; }
    }

    public sealed class ZItemDef
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string BaseItem { get; set; } = "Coin";
        public ZVec Scale { get; set; }

        public bool HintOnPickup { get; set; } = true;
        public bool HintOnEquip { get; set; } = true;
        public float HintSeconds { get; set; } = 4f;

        public string GlowColor { get; set; }

        public bool BlockUse { get; set; }

        public bool BlockDrop { get; set; }

        public bool Ignore914 { get; set; } = true;

        public int Uses { get; set; }

        public float UseCooldown { get; set; }

        public float DamageMultiplier { get; set; } = 1f;

        public int MagazineSize { get; set; }

        public bool InfiniteAmmo { get; set; }

        public List<string> AllowedRoles { get; set; } = new List<string>();

        public int RoundLimit { get; set; }

        public List<ZSpawnDef> Spawns { get; set; } = new List<ZSpawnDef>();
    }

    public sealed class ZEffectDef
    {
        public string Effect { get; set; }
        public int Intensity { get; set; } = 1;

        public float Duration { get; set; }
    }

    public sealed class ZAmmoDef
    {
        public string Ammo { get; set; }
        public int Amount { get; set; }
    }

    public sealed class ZRoleDef
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string BaseRole { get; set; } = "ClassD";

        public float Health { get; set; }

        public float ArtificialHealth { get; set; }
        public float HumeShield { get; set; }
        public ZVec Scale { get; set; }

        public string Info { get; set; }

        public bool HideRoleName { get; set; } = true;

        public List<string> Items { get; set; } = new List<string>();

        public List<ZAmmoDef> Ammo { get; set; } = new List<ZAmmoDef>();
        public List<ZEffectDef> Effects { get; set; } = new List<ZEffectDef>();

        public bool KeepInventory { get; set; }

        public bool KeepPosition { get; set; }

        public List<ZSpawnDef> Spawns { get; set; } = new List<ZSpawnDef>();

        public string SpawnHint { get; set; }
        public string SpawnBroadcast { get; set; }
        public float MessageSeconds { get; set; } = 8f;
        public string SpawnCassie { get; set; }
        public string DeathCassie { get; set; }

        public string AutoAssign { get; set; } = "none";

        public List<string> Replaces { get; set; } = new List<string>();

        public float Chance { get; set; } = 100f;

        public int MaxAlive { get; set; }

        public int MinPlayers { get; set; }

        public float DamageMultiplier { get; set; } = 1f;
        public float DamageTakenMultiplier { get; set; } = 1f;
        public bool CanPickUpItems { get; set; } = true;
        public bool CanDropItems { get; set; } = true;
        public bool CanUseDoors { get; set; } = true;
        public bool CanTriggerTesla { get; set; } = true;
        public bool CanEscape { get; set; } = true;

        public List<string> FriendlyTeams { get; set; } = new List<string>();
    }

    public sealed class ZCommandDef
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public List<string> Aliases { get; set; } = new List<string>();
        public string Description { get; set; }

        public bool InPlayerConsole { get; set; } = true;

        public bool InRemoteAdmin { get; set; }
        public bool InServerConsole { get; set; }

        public string Permission { get; set; }

        public float Cooldown { get; set; }

        public List<ZFieldDef> Inputs { get; set; } = new List<ZFieldDef>();
    }

    public sealed class ZMenuDef
    {
        public string Id { get; set; }

        public string Title { get; set; }

        public string Description { get; set; }
        public List<ZMenuEntryDef> Entries { get; set; } = new List<ZMenuEntryDef>();
    }

    public sealed class ZMenuEntryDef
    {
        public string Id { get; set; }

        public string Kind { get; set; } = "button";

        public string Label { get; set; }
        public string Hint { get; set; }

        public string ButtonText { get; set; } = "OK";
        public float HoldSeconds { get; set; }

        public string OptionA { get; set; } = "On";
        public string OptionB { get; set; } = "Off";
        public bool DefaultB { get; set; }

        public float Min { get; set; }
        public float Max { get; set; } = 100f;
        public float Default { get; set; }
        public bool WholeNumbers { get; set; }

        public List<string> Options { get; set; } = new List<string>();
        public int DefaultOption { get; set; }

        public string Key { get; set; } = "None";

        public bool AllowSpectators { get; set; }
        public int CharacterLimit { get; set; } = 64;
        public string Placeholder { get; set; }
    }

    public sealed class ZZoneDef
    {
        public string Id { get; set; }
        public ZObjectRef Object { get; set; }

        public string Shape { get; set; } = "box";

        public ZVec Center { get; set; } = new ZVec();
        public ZVec Size { get; set; } = new ZVec(2f, 2f, 2f);

        public ZVec Rotation { get; set; } = new ZVec();

        public string Room { get; set; }

        public bool Disabled { get; set; }
    }

    public sealed class ZPointDef
    {
        public string Id { get; set; }
        public ZObjectRef Object { get; set; }
        public ZVec Position { get; set; } = new ZVec();
        public ZVec Rotation { get; set; } = new ZVec();

        public string Room { get; set; }
    }

    public sealed class ZHudDef
    {
        public string Id { get; set; }
        public string Text { get; set; }

        public float Height { get; set; } = 50f;

        public string Align { get; set; } = "center";

        public int Size { get; set; } = 24;

        public bool AlwaysOn { get; set; }

        public string VisibleWhen { get; set; }

        public string Look { get; set; } = "text";

        public string Title { get; set; }

        public string Value { get; set; }

        public string Place { get; set; } = "topleft";

        public float Width { get; set; } = 420f;

        public string Color { get; set; }

        public string Background { get; set; }

        [JsonIgnore]
        public bool IsPanel => IsBar || ZNames.Same(Look, "box") || ZNames.Same(Look, "table");

        [JsonIgnore]
        public bool IsBar => ZNames.Same(Look, "bar");
    }

    public sealed class ZOutcomeDef
    {
        public string Item { get; set; }

        public float Weight { get; set; } = 1f;
    }

    public sealed class ZRecipeDef
    {
        public string Id { get; set; }

        public string Input { get; set; }

        public string Setting { get; set; }

        public List<ZOutcomeDef> Outcomes { get; set; } = new List<ZOutcomeDef>();
    }

    public sealed class ZLootEntryDef
    {
        public string Item { get; set; }

        public int Min { get; set; } = 1;
        public int Max { get; set; } = 1;
        public float Weight { get; set; } = 1f;
    }

    public sealed class ZLootDef
    {
        public string Id { get; set; }
        public int Rolls { get; set; } = 1;
        public List<ZLootEntryDef> Entries { get; set; } = new List<ZLootEntryDef>();
    }

    public sealed class ZNpcDef
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Role { get; set; } = "Tutorial";
        public string CustomRole { get; set; }
        public ZObjectRef Object { get; set; }
        public ZPointDef Point { get; set; }
        public ZVec Scale { get; set; }
        public List<string> Items { get; set; } = new List<string>();
        public float Health { get; set; }
        public bool GodMode { get; set; } = true;
        public string Info { get; set; }

        public bool SpawnOnStart { get; set; } = true;

        public float LookRange { get; set; } = 6f;

        public float TalkRange { get; set; } = 3f;

        public List<string> Patrol { get; set; } = new List<string>();

        public float PatrolWait { get; set; } = 2f;

        public bool Wander { get; set; }

        public float WanderRadius { get; set; }

        public string OpensDoors { get; set; } = "normal";
        public float RespawnSeconds { get; set; }
    }

    internal static class ZRepair
    {
        public static void Repair(ZBundle bundle)
        {
            bundle.Settings = List(bundle.Settings);
            bundle.Variables = List(bundle.Variables);
            bundle.Functions = List(bundle.Functions);
            bundle.Scripts = List(bundle.Scripts);
            bundle.Items = List(bundle.Items);
            bundle.Roles = List(bundle.Roles);
            bundle.Commands = List(bundle.Commands);
            bundle.Menus = List(bundle.Menus);
            bundle.Zones = List(bundle.Zones);
            bundle.Points = List(bundle.Points);
            bundle.Huds = List(bundle.Huds);
            bundle.Recipes = List(bundle.Recipes);
            bundle.Loot = List(bundle.Loot);
            bundle.Npcs = List(bundle.Npcs);

            Stack<List<ZBlockDef>> blocks = new Stack<List<ZBlockDef>>();
            Routines(bundle.Functions, blocks);
            foreach (ZScriptDef script in bundle.Scripts)
            {
                script.Owners = List(script.Owners);
                script.Variables = List(script.Variables);
                script.Functions = List(script.Functions);
                script.Triggers = List(script.Triggers);
                Routines(script.Functions, blocks);
                foreach (ZTriggerDef trigger in script.Triggers)
                {
                    trigger.Args = Args(trigger.Args);
                    trigger.Conditions = List(trigger.Conditions);
                    blocks.Push(trigger.Blocks = List(trigger.Blocks));
                }
            }

            while (blocks.Count > 0)
            {
                foreach (ZBlockDef block in blocks.Pop())
                {
                    block.Args = Args(block.Args);
                    blocks.Push(block.Body = List(block.Body));
                    blocks.Push(block.Else = List(block.Else));
                }
            }

            foreach (ZItemDef item in bundle.Items)
            {
                item.AllowedRoles = List(item.AllowedRoles);
                item.Spawns = List(item.Spawns);
            }

            foreach (ZRoleDef role in bundle.Roles)
            {
                role.Items = List(role.Items);
                role.Ammo = List(role.Ammo);
                role.Effects = List(role.Effects);
                role.Spawns = List(role.Spawns);
                role.Replaces = List(role.Replaces);
                role.FriendlyTeams = List(role.FriendlyTeams);
            }

            foreach (ZCommandDef command in bundle.Commands)
            {
                command.Aliases = List(command.Aliases);
                command.Inputs = List(command.Inputs);
            }

            foreach (ZMenuDef menu in bundle.Menus)
            {
                menu.Entries = List(menu.Entries);
                foreach (ZMenuEntryDef entry in menu.Entries)
                    entry.Options = List(entry.Options);
            }

            foreach (ZRecipeDef recipe in bundle.Recipes)
                recipe.Outcomes = List(recipe.Outcomes);
            foreach (ZLootDef loot in bundle.Loot)
                loot.Entries = List(loot.Entries);
            foreach (ZNpcDef npc in bundle.Npcs)
            {
                npc.Items = List(npc.Items);
                npc.Patrol = List(npc.Patrol);
            }
        }

        private static void Routines(List<ZRoutineDef> routines, Stack<List<ZBlockDef>> blocks)
        {
            foreach (ZRoutineDef routine in routines)
            {
                routine.Inputs = List(routine.Inputs);
                blocks.Push(routine.Blocks = List(routine.Blocks));
            }
        }

        private static List<T> List<T>(List<T> list) where T : class
        {
            if (list == null)
                return new List<T>();
            list.RemoveAll(x => x == null);
            return list;
        }

        private static Dictionary<string, ZArg> Args(Dictionary<string, ZArg> args)
        {
            if (args == null)
                return new Dictionary<string, ZArg>();
            foreach (string name in args.Where(x => x.Value == null).Select(x => x.Key).ToList())
                args.Remove(name);
            return args;
        }
    }
}
