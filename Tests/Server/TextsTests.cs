using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using LabApi.Features.Wrappers;

namespace ZamertNext.ServerTests
{
    public static class TextsTests
    {
        private static readonly Regex EnglishWord = new Regex(
            "\\b(the|and|with|when|before|after|player|players|door|doors|item|items|room|rooms|event|events|cancel|cancelled|happens|damage|health|is|are|was|were|you|your|of|to|for|from|this|that|it|will|round|start|team|kill|killed|dead|alive|shield|effect|effects)\\b",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private static readonly Regex TurkishLetter = new Regex("[ğşıİĞŞöüçÖÜÇ]", RegexOptions.CultureInvariant);

        private static readonly string[] OwnGroups = { "Project", "Signal", "Timer", "Variable" };

        private static readonly string[] DocumentedTypes =
        {
            "Player", "Item", "FirearmItem", "UsableItem", "ConsumableItem", "KeycardItem", "RadioItem", "MicroHIDItem", "JailbirdItem", "CoinItem", "ThrowableItem", "LightItem", "BodyArmorItem",
            "Scp330Item", "Scp268Item", "Scp244Item", "Scp1344Item", "Scp1509Item", "Scp127Firearm", "AmmoItem", "RevolverFirearm", "ShotgunFirearm",
            "Pickup", "AmmoPickup", "FirearmPickup", "KeycardPickup", "RadioPickup", "MicroHIDPickup", "JailbirdPickup", "Scp330Pickup", "Scp244Pickup", "Scp1509Pickup", "Scp1576Pickup",
            "Projectile", "TimedGrenadeProjectile", "ExplosiveGrenadeProjectile", "FlashbangProjectile", "Scp018Projectile", "Scp2176Projectile",
            "Door", "BreakableDoor", "CheckpointDoor", "ElevatorDoor", "Gate", "Timed173Gate", "BulkheadDoor", "DoorCrusher",
            "Room", "Elevator", "Generator", "Tesla", "LightsController", "Locker", "LockerChamber", "StandardLocker", "LargeLocker", "WallCabinet", "PedestalLocker", "ExperimentalWeaponLocker", "MicroPedestal", "RifleRackLocker",
            "Camera", "Window", "Workstation", "Hazard", "DecayableHazard", "AmnesticCloudHazard", "TantrumHazard", "Ragdoll", "PocketTeleport", "PocketItem", "Structure",
            "AdminToy", "PrimitiveObjectToy", "LightSourceToy", "SpeakerToy", "TextToy", "CameraToy", "CapybaraToy", "InteractableToy", "ShootingTargetToy", "WaypointToy", "SpawnableCullingParent",
            "RespawnWave", "MtfWave", "ChaosWave", "MiniRespawnWave", "RespawnWaves", "Round", "Server", "Map", "Warhead", "Decontamination", "Announcer", "Scp914Room", "Effect",
            "Whitelist", "ReservedSlots",
        };

        private static readonly string[] LabelledEnums =
        {
            "ItemType", "RoleTypeId", "Team", "Faction", "FacilityZone", "RoomName", "RoomShape", "DoorName", "DoorPermissionFlags", "DoorLockReason", "ElevatorGroup", "Scp914KnobSetting",
            "RoleChangeReason", "RoleSpawnFlags", "ItemCategory", "CandyKindID", "PlayerMovementState", "EmotionPresetType", "LeadingTeam", "EscapeScenarioType", "ExplosionType",
            "RadioRangeLevel", "Scp096RageState", "Scp079PingType", "IntercomState", "CommandType", "BanType", "DecalPoolType", "HitmarkerType", "Scp127Tier", "Scp173SoundId", "Scp939LungeState",
            "Scp914Mode", "ElevatorSequence", "SequenceState", "DoorDamageType", "DecontaminationStatus", "WarheadScenarioType", "ItemAddReason", "JailbirdWearState", "ItemTierFlags", "MicroHidPhase",
            "MicroHidFiringMode", "FiringState", "Scp244State", "Scp1344Status", "WorkstationStatus", "ServerShutdownState", "VoiceChatChannel", "PlayerSorting", "ConsumeError", "GeneratorColliderId",
            "ChamberState", "CloudState", "ColliderShape", "EffectClassification", "PrimitiveType", "PrimitiveFlags", "LightType", "LightShape", "LightShadows", "VoiceLinePriority",
            "PlayerInfoArea", "BroadcastFlags", "NextRoundAction", "Scp914InteractCode", "Scp914Sound", "JailbirdMessageType", "Scp1509MessageType", "AttachmentName",
        };

        private const BindingFlags Fields = BindingFlags.NonPublic | BindingFlags.Static;

        private static IEnumerable<string> LabApiEvents()
        {
            return typeof(Player).Assembly.GetTypes()
                .Where(x => x.Namespace == "LabApi.Events.Handlers" && x.IsPublic)
                .SelectMany(handlers =>
                {
                    string group = handlers.Name.EndsWith("Events", StringComparison.Ordinal) ? handlers.Name.Substring(0, handlers.Name.Length - 6) : handlers.Name;
                    return handlers.GetFields(BindingFlags.Public | BindingFlags.Static).Where(x => typeof(LabApi.Events.LabEvent).IsAssignableFrom(x.FieldType) && !x.IsDefined(typeof(ObsoleteAttribute), false)).Select(x => group + "." + x.Name);
                });
        }

        private static IDictionary Texts(string field)
        {
            Type texts = typeof(ZRegistry).Assembly.GetType("ZamertNext.ZCatalogTexts", true);
            return (IDictionary)texts.GetField(field, Fields).GetValue(null);
        }

        private static string Plain(ZText text) => (text?.En ?? string.Empty) + " " + (text?.Tr ?? string.Empty);

        private static void CheckText(Test t, ZText text, string where, bool required = true)
        {
            if (text == null || text.IsEmpty)
            {
                t.True(!required, where + " has no text");
                return;
            }

            t.True(!string.IsNullOrWhiteSpace(text.En) && !string.IsNullOrWhiteSpace(text.Tr), where + " needs English and Turkish");
            if (string.IsNullOrWhiteSpace(text.En) || string.IsNullOrWhiteSpace(text.Tr))
                return;
            t.True(!TurkishLetter.IsMatch(text.En), where + " has Turkish letters in the English text: " + text.En);
            Match english = EnglishWord.Match(text.Tr);
            t.True(!english.Success, where + " has the English word '" + english.Value + "' in the Turkish text: " + text.Tr);
            t.True(text.En.IndexOf('!') < 0 && text.Tr.IndexOf('!') < 0, where + " has an exclamation mark");
            t.True(text.En == text.En.Trim() && text.Tr == text.Tr.Trim() && text.En.IndexOf("  ", StringComparison.Ordinal) < 0 && text.Tr.IndexOf("  ", StringComparison.Ordinal) < 0, where + " has odd spaces");
        }

        [ZTest("texts.events", Timeout = 120f)]
        public static IEnumerator<float> EventTexts(Test t)
        {
            ZCatalog catalog = ZRegistry.Catalog;
            List<string> expected = LabApiEvents().ToList();
            t.Note(expected.Count + " LabAPI events");
            t.True(expected.Count >= 300, "LabAPI events were found");

            foreach (string id in expected)
            {
                ZEventDef ev = catalog.FindEvent(id);
                t.True(ev != null, id + " is missing in the catalog");
                if (ev == null)
                    continue;

                CheckText(t, ev.Title, id + " title");
                CheckText(t, ev.Help, id + " help");
                t.True(ev.Title != null && !(ev.Title.En ?? string.Empty).Contains(": "), id + " still has the default title " + ev.Title?.En);
                t.True(catalog.FindCategory(ev.Category) != null, id + " is in the unknown category " + ev.Category);
                t.True(!string.IsNullOrWhiteSpace(ev.Keywords), id + " has no search words");
                string help = ev.Help?.En ?? string.Empty;
                string helpTr = ev.Help?.Tr ?? string.Empty;
                if (ev.Cancellable)
                    t.True(help.IndexOf("Cancel", StringComparison.Ordinal) >= 0 && helpTr.IndexOf("ptal", StringComparison.Ordinal) >= 0, id + " can be cancelled and its help must say what cancelling does");
                else
                    t.True(help.IndexOf("Cancel", StringComparison.Ordinal) < 0 && helpTr.IndexOf("ptal", StringComparison.Ordinal) < 0, id + " cannot be cancelled but its help talks about cancelling");
                t.True(!OwnGroups.Contains(id.Substring(0, id.IndexOf('.'))), id + " belongs to ZAMERT itself");
            }

            foreach (IGrouping<string, ZEventDef> group in catalog.Events.GroupBy(x => x.Category))
            {
                foreach (IGrouping<string, ZEventDef> same in group.GroupBy(x => x.Title?.En ?? x.Id, ZNames.Comparer).Where(x => x.Count() > 1))
                    t.True(false, "events " + string.Join(", ", same.Select(x => x.Id)) + " in " + group.Key + " share the title " + same.Key);
                foreach (IGrouping<string, ZEventDef> same in group.GroupBy(x => x.Title?.Tr ?? x.Id, ZNames.Comparer).Where(x => x.Count() > 1))
                    t.True(false, "events " + string.Join(", ", same.Select(x => x.Id)) + " in " + group.Key + " share the Turkish title " + same.Key);
            }

            IEnumerable<ZEventDef> own = expected.Select(catalog.FindEvent).Where(x => x != null);
            t.Note(own.Count(x => x.Advanced) + " advanced and " + own.Count(x => x.Frequent) + " frequent events, " + own.Select(x => x.Category).Distinct().Count() + " categories");
            t.True(own.Count(x => x.Advanced) >= 10 && own.Count(x => x.Frequent) >= 10, "technical and frequent events are marked");
            yield break;
        }

        [ZTest("texts.languages")]
        public static IEnumerator<float> Languages(Test t)
        {
            ZLanguage before = ZText.Language;
            try
            {
                foreach (ZLanguage language in new[] { ZLanguage.Ru, ZLanguage.Zh, ZLanguage.Ko })
                {
                    ZText.Language = language;
                    ZActionDef heal = ZRegistry.Catalog.FindAction("player.heal");
                    t.True(heal.Title.ToString() != heal.Title.En && ZTranslations.Find(language, heal.Title.En) == heal.Title.ToString(), language + ": block titles are translated: " + heal.Title);
                    string said = ZText.Pick(ZText.F("There is no point called '{0}'.", "x"), "-");
                    t.True(said.Contains("x") && !said.StartsWith("There", StringComparison.Ordinal), language + ": messages with values too: " + said);
                }

                ZText.Language = ZLanguage.En;
                t.Equal("Heal players", ZRegistry.Catalog.FindAction("player.heal").Title.ToString(), "English");
            }
            finally
            {
                ZText.Language = before;
            }

            yield break;
        }

        [ZTest("texts.keys")]
        public static IEnumerator<float> KeysAreReal(Test t)
        {
            ZCatalog catalog = ZRegistry.Catalog;
            foreach (DictionaryEntry entry in Texts("Events"))
                t.True(catalog.FindEvent((string)entry.Key) != null, "text for the unknown event " + entry.Key);

            foreach (DictionaryEntry entry in Texts("Members"))
            {
                string path = (string)entry.Key;
                int dot = path.IndexOf('.');
                ZTypeDef type = dot > 0 ? catalog.FindType(path.Substring(0, dot)) : null;
                t.True(type != null, "help for a member of the unknown type " + path);
                t.True(type == null || type.FindMember(path.Substring(dot + 1)) != null, "help for the unknown member " + path + " (members are listed under the type that declares them)");
                CheckText(t, (ZText)entry.Value, "member " + path);
            }

            HashSet<string> valueNames = new HashSet<string>(catalog.Events.SelectMany(x => x.Values).Select(x => x.Name), StringComparer.Ordinal);
            foreach (DictionaryEntry entry in Texts("EventValues"))
            {
                t.True(valueNames.Contains((string)entry.Key), "help for the unknown event value " + entry.Key);
                CheckText(t, (ZText)entry.Value, "event value " + entry.Key);
            }

            Dictionary<string, Type> gameEnums = new Dictionary<string, Type>(StringComparer.Ordinal);
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type[] types;
                try
                {
                    types = assembly.GetTypes();
                }
                catch (ReflectionTypeLoadException error)
                {
                    types = error.Types.Where(x => x != null).ToArray();
                }

                foreach (Type type in types)
                    if (type.IsEnum && type.IsPublic && !gameEnums.ContainsKey(type.Name))
                        gameEnums[type.Name] = type;
            }

            foreach (DictionaryEntry entry in Texts("EnumLabels"))
            {
                string name = (string)entry.Key;
                ZEnumDef known = catalog.FindEnum(name);
                IEnumerable<string> real = known != null ? known.Values : gameEnums.TryGetValue(name, out Type found) ? Enum.GetNames(found) : null;
                t.True(real != null, "labels for the unknown enum " + name);
                if (real == null)
                    continue;

                HashSet<string> values = new HashSet<string>(real, StringComparer.Ordinal);
                Dictionary<string, string> used = new Dictionary<string, string>(StringComparer.Ordinal);
                foreach (DictionaryEntry label in (IDictionary)entry.Value)
                {
                    t.True(values.Contains((string)label.Key), "label for " + name + "." + label.Key + ", which is not a value of the enum");
                    ZText text = (ZText)label.Value;
                    CheckText(t, text, "label " + name + "." + label.Key);
                    foreach (string word in new[] { ZNames.Fold(text.En), ZNames.Fold(text.Tr) })
                    {
                        t.True(!used.TryGetValue(word, out string other) || other == (string)label.Key, name + "." + label.Key + " and " + name + "." + other + " share the label " + word);
                        used[word] = (string)label.Key;
                    }
                }
            }

            yield break;
        }

        [ZTest("texts.members")]
        public static IEnumerator<float> MemberTexts(Test t)
        {
            ZCatalog catalog = ZRegistry.Catalog;
            int count = 0;
            foreach (string name in DocumentedTypes)
            {
                ZTypeDef type = catalog.FindType(name);
                t.True(type != null, "the documented type " + name + " does not exist any more");
                if (type == null)
                    continue;

                foreach (ZValueDef member in type.Members)
                {
                    count++;
                    t.True(member.Help != null && !member.Help.IsEmpty, name + "." + member.Name + " has no help");
                }
            }

            t.Note(count + " members of " + DocumentedTypes.Length + " types");
            yield break;
        }

        [ZTest("texts.eventvalues")]
        public static IEnumerator<float> EventValueTexts(Test t)
        {
            ZCatalog catalog = ZRegistry.Catalog;
            string[] important = { "player", "attacker", "target", "item", "pickup", "door", "room", "damage", "oldRole", "newRole", "changeReason", "generator", "elevator", "locker", "tesla", "wave", "ragdoll", "zone", "faction", "position" };
            foreach (string name in important)
            {
                ZValueDef value = catalog.Events.SelectMany(x => x.Values).FirstOrDefault(x => x.Name == name);
                t.True(value != null, "no event has a value called " + name);
                t.True(value == null || value.Help != null && !value.Help.IsEmpty, "the event value " + name + " has no help");
            }

            yield break;
        }

        [ZTest("texts.enums")]
        public static IEnumerator<float> EnumTexts(Test t)
        {
            ZCatalog catalog = ZRegistry.Catalog;
            int labels = 0;
            foreach (string name in LabelledEnums)
            {
                ZEnumDef enumeration = catalog.FindEnum(name);
                if (enumeration == null)
                {
                    t.Note(name + " is not used by anything in this build");
                    continue;
                }

                t.True(enumeration.Labels != null, name + " has no labels");
                foreach (string value in enumeration.Values)
                {
                    bool has = enumeration.Labels != null && enumeration.Labels.ContainsKey(value);
                    t.True(has, name + "." + value + " has no label");
                    labels += has ? 1 : 0;
                }
            }

            t.Note(labels + " labels");

            ZEnumDef role = catalog.FindEnum("RoleTypeId");
            t.True(role != null && role.FindValue("D sınıfı") == "ClassD", "the Turkish label of Class-D finds the value");
            ZEnumDef item = catalog.FindEnum("ItemType");
            t.True(item != null && item.FindValue("O5 kartı") == "KeycardO5", "the Turkish label of the O5 card finds the value");
            yield break;
        }

        [ZTest("texts.effects")]
        public static IEnumerator<float> EffectTexts(Test t)
        {
            ZTypeDef effect = ZRegistry.Catalog.FindType("Effect");
            t.True(effect != null && effect.Members.Count >= 8, "the effect type has members");
            foreach (ZValueDef member in effect?.Members ?? new List<ZValueDef>())
                t.Note("Effect." + member.Name + " : " + member.Type + (member.Writable ? " (writable)" : string.Empty));
            yield break;
        }
    }
}
