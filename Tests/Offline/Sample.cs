using System.Collections.Generic;
using System.Linq;

namespace ZamertNext.Tests
{
    internal static class Sample
    {
        public static ZCatalog Catalog()
        {
            ZCatalog catalog = new ZCatalog();
            catalog.Actions.AddRange(ZFlow.Definitions());
            catalog.Actions.Add(new ZActionDef
            {
                Id = "player.heal", Category = "player", Title = new ZText("Heal", "İyileştir"),
                Params =
                {
                    new ZParamDef { Name = "Players", Type = "list:Player", Default = "player" },
                    new ZParamDef { Name = "Amount", Type = "number", Default = "50", Min = 0, Max = 1000 },
                },
            });
            catalog.Actions.Add(new ZActionDef
            {
                Id = "ui.hint", Category = "ui", Title = new ZText("Show a hint", "İpucu göster"),
                Params =
                {
                    new ZParamDef { Name = "Players", Type = "list:Player", Default = "player" },
                    new ZParamDef { Name = "Text", Type = "text", Picker = "multiline" },
                    new ZParamDef { Name = "Seconds", Type = "number", Default = "3" },
                },
            });
            catalog.Actions.Add(new ZActionDef
            {
                Id = "item.give", Category = "item", Title = new ZText("Give an item", "Eşya ver"), Returns = "Item",
                Params =
                {
                    new ZParamDef { Name = "Players", Type = "list:Player", Default = "player" },
                    new ZParamDef { Name = "Item", Type = "text", Picker = "anyitem" },
                },
            });
            catalog.Actions.Add(new ZActionDef
            {
                Id = "object.move", Category = "object", Title = new ZText("Move an object", "Objeyi taşı"),
                Params =
                {
                    new ZParamDef { Name = "Object", Type = "SceneObject", Default = "this" },
                    new ZParamDef { Name = "By", Type = "vector", Default = "vec(0, 1, 0)" },
                },
            });
            catalog.Actions.Add(new ZActionDef
            {
                Id = "player.setrole", Category = "player", Title = new ZText("Set role", "Rol ver"),
                Params =
                {
                    new ZParamDef { Name = "Players", Type = "list:Player", Default = "player" },
                    new ZParamDef { Name = "Role", Type = "enum:RoleTypeId" },
                },
            });

            catalog.Events.Add(new ZEventDef
            {
                Id = "Player.Hurting", Category = "player", Title = new ZText("Player is being hurt", "Oyuncu hasar alırken"), Cancellable = true,
                Values =
                {
                    Value("player", "Player"), Value("attacker", "Player"), Value("damage", "number", true),
                },
            });
            catalog.Events.Add(new ZEventDef { Id = "Player.Joined", Category = "player", Title = new ZText("Player joined", "Oyuncu katıldı"), Values = { Value("player", "Player") } });
            catalog.Events.Add(new ZEventDef { Id = "Server.RoundStarted", Category = "server", Title = new ZText("Round started", "Raunt başladı") });
            catalog.Events.Add(new ZEventDef
            {
                Id = "Timer.Every", Category = "time", Title = new ZText("Every few seconds", "Belirli aralıklarla"),
                Params = { new ZParamDef { Name = "Seconds", Type = "number", Default = "1", Min = 0.1 } },
                Values = { Value("tick", "number") },
            });
            catalog.Events.Add(new ZEventDef { Id = "Object.Interacted", Owner = "object", Category = "object", Title = new ZText("Object used", "Obje kullanıldı"), Values = { Value("player", "Player") } });
            catalog.Events.Add(new ZEventDef { Id = "Command.Used", Owner = "command", Category = "command", Title = new ZText("Command used", "Komut kullanıldı"), Values = { Value("player", "Player") } });

            catalog.Globals.Add(Value("everyone", "list:Player"));
            catalog.Globals.Add(Value("scps", "list:Player"));
            catalog.Globals.Add(Value("roundTime", "number"));

            catalog.Types.Add(new ZTypeDef
            {
                Name = "Player",
                Members =
                {
                    Value("Nickname", "text"), Value("Health", "number", true), Value("MaxHealth", "number", true), Value("Role", "enum:RoleTypeId", true),
                    Value("Position", "vector", true), Value("IsAlive", "bool"), Value("CurrentItem", "Item"), Value("Items", "list:Item"), Value("Room", "Room"),
                    Value("GameObject", "SceneObject"),
                    new ZValueDef { Name = "Count", Type = "number", Static = true },
                },
                Methods =
                {
                    new ZFunctionDef { Name = "HasItem", Returns = "bool", Params = { new ZParamDef { Name = "item", Type = "enum:ItemType" } } },
                },
            });
            catalog.Types.Add(new ZTypeDef { Name = "Item", Members = { Value("Type", "enum:ItemType"), Value("Serial", "number") } });
            catalog.Types.Add(new ZTypeDef { Name = "KeycardItem", Base = "Item", Members = { Value("Levels", "number") } });
            catalog.Types.Add(new ZTypeDef { Name = "FirearmItem", Base = "Item", Members = { Value("Ammo", "number", true), Value("Flashlight", "bool") } });
            catalog.Types.Add(new ZTypeDef { Name = "LightItem", Base = "Item", Members = { Value("Flashlight", "bool", true), Value("Mode", "text") } });
            catalog.Types.Add(new ZTypeDef { Name = "RadioItem", Base = "Item", Members = { Value("Mode", "number") } });
            catalog.Types.Add(new ZTypeDef { Name = "Room", Members = { Value("Name", "enum:RoomName"), Value("Position", "vector") } });
            catalog.Types.Add(new ZTypeDef { Name = "SceneObject", Members = { Value("Position", "vector", true), Value("Name", "text") } });
            catalog.Types.Add(new ZTypeDef { Name = "Round", Static = true, Members = { new ZValueDef { Name = "IsStarted", Type = "bool", Static = true }, new ZValueDef { Name = "IsLocked", Type = "bool", Static = true, Writable = true } } });
            catalog.Types.Add(new ZTypeDef { Name = "vector", Members = { Value("x", "number"), Value("y", "number"), Value("z", "number"), Value("Length", "number") } });
            catalog.Types.Add(new ZTypeDef { Name = "text", Members = { Value("Length", "number") }, Methods = { new ZFunctionDef { Name = "Upper", Returns = "text" } } });
            catalog.Types.Add(new ZTypeDef { Name = "list", Members = { Value("Count", "number"), Value("First", "element"), Value("Random", "element") } });

            catalog.Enums.Add(new ZEnumDef { Name = "RoleTypeId", Values = { "None", "ClassD", "Scientist", "Scp173", "Scp049", "FacilityGuard", "Spectator", "Tutorial" } });
            catalog.Enums.Add(new ZEnumDef { Name = "ItemType", Values = { "None", "KeycardO5", "KeycardJanitor", "Medkit", "Coin", "GunCOM15", "Ammo9x19" } });
            catalog.Enums.Add(new ZEnumDef { Name = "RoomName", Values = { "Lcz914", "LczArmory", "Outside" } });
            catalog.Enums.Add(new ZEnumDef { Name = "DoorPermissionFlags", Flags = true, Values = { "None", "Checkpoints", "Intercom" } });

            catalog.Functions.Add(new ZFunctionDef { Name = "vec", Returns = "vector", Params = { Param("x", "number"), Param("y", "number"), Param("z", "number") } });
            catalog.Functions.Add(new ZFunctionDef { Name = "random", Returns = "number", Params = { Param("from", "number"), Param("to", "number") } });
            catalog.Functions.Add(new ZFunctionDef { Name = "max", Returns = "number", Params = { new ZParamDef { Name = "values", Type = "number", Rest = true } } });
            catalog.Functions.Add(new ZFunctionDef { Name = "distance", Returns = "number", Params = { Param("a", "vector"), Param("b", "vector") } });
            catalog.Functions.Add(new ZFunctionDef { Name = "where", Returns = "same", Params = { Param("list", "list:any"), new ZParamDef { Name = "rule", Type = ZParamKind.LambdaBool } } });
            catalog.Functions.Add(new ZFunctionDef { Name = "map", Returns = "list:lambda", Params = { Param("list", "list:any"), new ZParamDef { Name = "rule", Type = ZParamKind.LambdaAny } } });
            catalog.Functions.Add(new ZFunctionDef { Name = "pick", Returns = "element", Params = { Param("list", "list:any") } });
            catalog.Functions.Add(new ZFunctionDef { Name = "count", Returns = "number", Params = { Param("list", "list:any") } });
            return catalog;
        }

        public static ZValueDef Value(string name, string type, bool writable = false) => new ZValueDef { Name = name, Type = type, Writable = writable };

        private static ZParamDef Param(string name, string type) => new ZParamDef { Name = name, Type = type };

        public static ZScope Scope()
        {
            ZScope scope = new ZScope();
            scope.Declare(new ZSymbol { Name = "score", Type = ZType.Number, Kind = ZSymbolKind.Variable, Writable = true, Definition = new ZVariableDef { Name = "score" } });
            scope.Declare(new ZSymbol { Name = "money", Type = ZType.Number, Kind = ZSymbolKind.Variable, Writable = true, Definition = new ZVariableDef { Name = "money", PerPlayer = true } });
            scope.Declare(new ZSymbol { Name = "names", Type = ZType.List(ZType.Text), Kind = ZSymbolKind.Variable, Writable = true, Definition = new ZVariableDef { Name = "names", Type = "list:text" } });
            scope.Declare(new ZSymbol { Name = "player", Type = ZType.Player, Kind = ZSymbolKind.Event });
            scope.Declare(new ZSymbol { Name = "attacker", Type = ZType.Player, Kind = ZSymbolKind.Event });
            return scope;
        }

        public static ZNode Bind(string text, ZType expected, out ZDiagnostics diagnostics, ZScope scope = null)
        {
            diagnostics = new ZDiagnostics();
            return new ZBinder(Catalog(), scope ?? Scope(), diagnostics, new ZPlace { Label = "test" }).Expression(text, expected);
        }

        public static ZBundle Bundle(string ev, params ZBlockDef[] blocks)
        {
            int id = 0;
            void Number(IEnumerable<ZBlockDef> list)
            {
                foreach (ZBlockDef block in list)
                {
                    block.Id = block.Id ?? "b" + ++id;
                    Number(block.Body);
                    Number(block.Else);
                }
            }

            Number(blocks);
            return new ZBundle
            {
                Name = "Test",
                Scripts =
                {
                    new ZScriptDef
                    {
                        Id = "s1", Name = "Script", Object = new ZObjectRef { Id = 1, Path = "Button" },
                        Triggers = { new ZTriggerDef { Id = "t1", Event = ev, Blocks = blocks.ToList() } },
                    },
                },
            };
        }

        public static ZBlockDef Block(string type, params string[] pairs)
        {
            ZBlockDef block = new ZBlockDef { Type = type };
            for (int i = 0; i + 1 < pairs.Length; i += 2)
                block.Args[pairs[i]] = new ZArg(pairs[i + 1]);
            return block;
        }
    }
}
