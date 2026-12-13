using System;

namespace ZamertNext.Features
{
    public abstract class ZItemEvent : ZSimpleEvent
    {
        protected ZItemEvent(string id, string en, string tr, string sentence, string sentenceTr, string help, string helpTr, string itemType, bool cancellable = false, string keywords = null, params ZValueDef[] extra)
            : base(Describe(id, en, tr, sentence, sentenceTr, help, helpTr, itemType, cancellable, keywords, extra))
        {
        }

        public static ZValueDef Value(string name, string type, string help, string helpTr, bool writable = false)
        {
            return new ZValueDef { Name = name, Type = type, Writable = writable, Help = new ZText(help, helpTr) };
        }

        public ZEventInstance Raise(string itemName, params object[] values) => RaiseFor(x => ZNames.Same(x, itemName), values);

        protected ZEventInstance RaiseFor(Func<string, bool> about, object[] values)
        {
            if (!HasListeners)
                return null;

            return Fire(trigger =>
            {
                string subject = trigger.Subject("item", "Item");
                return string.IsNullOrEmpty(subject) || about(subject);
            }, values);
        }

        private static ZEventDef Describe(string id, string en, string tr, string sentence, string sentenceTr, string help, string helpTr, string itemType, bool cancellable, string keywords, ZValueDef[] extra)
        {
            ZEventDef definition = new ZEventDef
            {
                Id = id,
                Category = ZCategories.Item,
                Title = new ZText(en, tr),
                Sentence = new ZText(sentence, sentenceTr),
                Help = new ZText(ZText.F("{0} Leave the item empty to mean the item this script is next to, or any item.", help),
                    ZText.FTr("{0} Eşya boşsa bu scriptin yanındaki eşya, o da yoksa her eşya demektir.", helpTr)),
                Owner = "item",
                Cancellable = cancellable,
                Keywords = keywords,
            };
            definition.Params.Add(new ZParamDef
            {
                Name = "Item",
                Type = "text",
                Picker = "customitem",
                Optional = true,
                Label = new ZText("Item", "Eşya"),
                Help = new ZText("The custom item this is about.", "Olayın ilgili olduğu özel eşya."),
            });
            definition.Values.Add(Value("player", "Player", "The player who has the item.", "Eşyası olan oyuncu."));
            definition.Values.Add(Value("item", itemType, "The item.", "Eşya."));
            definition.Values.AddRange(extra);
            return definition;
        }
    }

    public sealed class ZItemPickedUpEvent : ZItemEvent
    {
        public static ZItemPickedUpEvent Instance { get; private set; }

        public ZItemPickedUpEvent() : base("Item.PickedUp", "Item picked up", "Eşya alınınca",
            "When {Item} is picked up", "{Item} yerden alınınca",
            "Runs when a player takes the item from the ground. Items handed out by blocks do not count.", "Oyuncu eşyayı yerden alınca çalışır. Bloklarla verilen eşyalar sayılmaz.",
            "Item", false, "pickup take al topla")
        {
            Instance = this;
        }
    }

    public sealed class ZItemDroppedEvent : ZItemEvent
    {
        public static ZItemDroppedEvent Instance { get; private set; }

        public ZItemDroppedEvent() : base("Item.Dropped", "Item dropped", "Eşya yere bırakılınca",
            "When {Item} is dropped", "{Item} yere bırakılınca",
            "Runs when a player drops or throws away the item, and when it falls because they died or were cuffed. 'item' is the item on the ground.",
            "Oyuncu eşyayı bırakınca ya da atınca, ölünce ya da kelepçelenince eşya yere düştüğünde de çalışır. 'item' yerdeki eşyadır.",
            "Pickup", false, "drop throw death bırak at")
        {
            Instance = this;
        }
    }

    public sealed class ZItemEquippedEvent : ZItemEvent
    {
        public static ZItemEquippedEvent Instance { get; private set; }

        public ZItemEquippedEvent() : base("Item.Equipped", "Item taken in hand", "Eşya ele alınınca",
            "When {Item} is taken in hand", "{Item} ele alınınca",
            "Runs when a player takes the item in hand.", "Oyuncu eşyayı eline alınca çalışır.",
            "Item", false, "equip hold select ele al")
        {
            Instance = this;
        }
    }

    public sealed class ZItemUnequippedEvent : ZItemEvent
    {
        public static ZItemUnequippedEvent Instance { get; private set; }

        public ZItemUnequippedEvent() : base("Item.Unequipped", "Item no longer in hand", "Eşya elden çıkınca",
            "When {Item} leaves the hand", "{Item} elden çıkınca",
            "Runs when a player stops holding the item: for another item or nothing, by dropping it, using it up or losing it.",
            "Oyuncu eşyayı artık elinde tutmayınca çalışır: başka eşya alınca, bırakınca, tüketince ya da kaybedince.",
            "Item", false, "unequip holster put away kaldır bırak")
        {
            Instance = this;
        }
    }

    public sealed class ZItemUsingEvent : ZItemEvent
    {
        public static ZItemUsingEvent Instance { get; private set; }

        public ZItemUsingEvent() : base("Item.Using", "Item about to be used", "Eşya kullanılmadan önce",
            "Before {Item} is used", "{Item} kullanılmadan önce",
            "Runs when a player starts to use the item. Cancel the event to stop it. Other items count their own action: a coin being flipped, a keycard inspected, a flashlight or radio switched, a melee weapon swung, a grenade about to be thrown.",
            "Oyuncu eşyayı kullanmaya başlayınca çalışır. Olayı iptal edersen kullanım durur. Diğer eşyalarda kendi hareketi sayılır: jeton atılması, kart incelenmesi, fener ya da telsizin açılıp kapanması, yakın dövüş silahının savrulması, bombanın atılmak üzere olması.",
            "Item", true, "use consume kullan")
        {
            Instance = this;
        }
    }

    public sealed class ZItemUsedEvent : ZItemEvent
    {
        public static ZItemUsedEvent Instance { get; private set; }

        public ZItemUsedEvent() : base("Item.Used", "Item used", "Eşya kullanılınca",
            "When {Item} has been used", "{Item} kullanılınca",
            "Runs after the item was used: also when a coin is flipped, a keycard inspected, a flashlight or radio switched or a melee weapon swung, and when its normal use is blocked. Guns run 'Weapon shot' and thrown items 'Item thrown' instead.",
            "Eşya kullanıldıktan sonra çalışır: jeton atılınca, kart incelenince, fener ya da telsiz açılıp kapanınca, yakın dövüş silahı savrulunca ve normal kullanımı kapalı eşyada da. Silahlarda bunun yerine 'Silah ateş edince', fırlatılan eşyalarda 'Eşya fırlatılınca' çalışır.",
            "Item", false, "use consume kullan")
        {
            Instance = this;
        }
    }

    public sealed class ZItemShootingEvent : ZItemEvent
    {
        public static ZItemShootingEvent Instance { get; private set; }

        public ZItemShootingEvent() : base("Item.Shooting", "Weapon about to shoot", "Silah ateş etmeden önce",
            "Before {Item} shoots", "{Item} ateş etmeden önce",
            "Runs before every shot. Cancel the event and nothing is fired.", "Her atıştan önce çalışır. Olayı iptal edersen ateş edilmez.",
            "Item", true, "shoot fire gun ateş")
        {
            Instance = this;
        }
    }

    public sealed class ZItemShotEvent : ZItemEvent
    {
        public static ZItemShotEvent Instance { get; private set; }

        public ZItemShotEvent() : base("Item.Shot", "Weapon shot", "Silah ateş edince",
            "When {Item} has shot", "{Item} ateş edince",
            "Runs after every shot, once even when a shotgun fires many pellets. 'target' is empty when no player was hit.",
            "Her atıştan sonra bir kez çalışır; pompalı birçok saçma atsa da. Oyuncu vurulmadıysa 'target' boştur.",
            "Item", false, "shoot fire gun hit ateş vur",
            Value("target", "Player", "The player who was hit, empty when nobody was.", "Vurulan oyuncu, kimse vurulmadıysa boş."),
            Value("position", "vector", "Where the shot hit.", "Atışın vurduğu yer."),
            Value("hit", "SceneObject", "The wall, door or other object that was hit, empty when it hit a player or nothing.", "Vurulan duvar, kapı ya da başka obje; oyuncuya ya da boşluğa gittiyse boş."))
        {
            Instance = this;
        }
    }

    public sealed class ZItemHittingEvent : ZItemEvent
    {
        public static ZItemHittingEvent Instance { get; private set; }

        public ZItemHittingEvent() : base("Item.Hitting", "Item about to hurt someone", "Eşya birine zarar vermeden önce",
            "Before {Item} hurts someone", "{Item} birine zarar vermeden önce",
            "Runs before a weapon or grenade hurts a player. Change 'damage' or cancel the event. 'item' is empty for a grenade.",
            "Silah ya da bomba bir oyuncuya zarar vermeden önce çalışır. 'damage' değiştirilebilir ya da olay iptal edilebilir. Bombalarda 'item' boştur.",
            "Item", true, "hit damage hurt vur hasar",
            Value("target", "Player", "The player who is hurt.", "Zarar gören oyuncu."),
            Value("damage", "number", "How much damage. Can be changed.", "Hasar miktarı. Değiştirilebilir.", true))
        {
            Instance = this;
        }
    }

    public sealed class ZItemReloadingEvent : ZItemEvent
    {
        public static ZItemReloadingEvent Instance { get; private set; }

        public ZItemReloadingEvent() : base("Item.Reloading", "Weapon about to reload", "Silah şarjör değiştirmeden önce",
            "Before {Item} reloads", "{Item} şarjör değiştirmeden önce",
            "Runs when a player starts to reload. Cancel the event and the weapon is not reloaded.", "Oyuncu şarjör değiştirmeye başlayınca çalışır. Olayı iptal edersen silah doldurulmaz.",
            "Item", true, "reload ammo şarjör")
        {
            Instance = this;
        }
    }

    public sealed class ZItemThrownEvent : ZItemEvent
    {
        public static ZItemThrownEvent Instance { get; private set; }

        public ZItemThrownEvent() : base("Item.Thrown", "Item thrown", "Eşya fırlatılınca",
            "When {Item} is thrown", "{Item} fırlatılınca",
            "Runs when a grenade or another throwable item leaves the player's hand. 'item' is the flying item.", "El bombası ya da fırlatılan başka bir eşya elden çıkınca çalışır. 'item' uçan eşyadır.",
            "Pickup", false, "throw grenade fırlat bomba")
        {
            Instance = this;
        }
    }

    public sealed class ZItemExplodedEvent : ZItemEvent
    {
        public static ZItemExplodedEvent Instance { get; private set; }

        public ZItemExplodedEvent() : base("Item.Exploded", "Item exploded", "Eşya patlayınca",
            "When {Item} explodes", "{Item} patlayınca",
            "Runs when a thrown grenade blows up. 'player' is who threw it.", "Fırlatılan bomba patlayınca çalışır. 'player' bombayı atan oyuncudur.",
            "Pickup", false, "explode grenade boom patla bomba",
            Value("position", "vector", "Where it exploded.", "Patladığı yer."))
        {
            Instance = this;
        }
    }

    public sealed class ZItemRefusedEvent : ZItemEvent
    {
        public static ZItemRefusedEvent Instance { get; private set; }

        public ZItemRefusedEvent() : base("Item.Refused", "Item refused", "Eşya reddedilince",
            "When a player may not pick up {Item}", "Oyuncu {Item} eşyasını alamayınca",
            "Runs when a player tries to pick up an item that their role may not take. 'item' is the item on the ground.", "Oyuncunun rolü eşyayı alamıyorsa ve almaya çalışırsa çalışır. 'item' yerdeki eşyadır.",
            "Pickup", false, "refuse deny not allowed reddet izin")
        {
            Instance = this;
        }
    }

    public sealed class ZItemUpgradedEvent : ZItemEvent
    {
        public static ZItemUpgradedEvent Instance { get; private set; }

        public ZItemUpgradedEvent() : base("Item.Upgraded", "Item processed by SCP-914", "Eşya SCP-914'ten geçince",
            "When SCP-914 has processed {Item}", "SCP-914 {Item} eşyasını işleyince",
            "Runs after SCP-914 processed an item, whether it went in or came out as this item. 'item' is what came out, empty when nothing did. 'player' is empty for an item that lay on the ground.",
            "SCP-914 bir eşyayı işledikten sonra çalışır; giren ya da çıkan bu eşya olabilir. 'item' çıkan eşyadır, hiçbir şey çıkmadıysa boştur. Yerdeki eşyalarda 'player' boştur.",
            "any", false, "914 upgrade craft işle",
            Value("setting", "text", "The knob setting: Rough, Coarse, OneToOne, Fine or VeryFine.", "Düğme ayarı: Rough, Coarse, OneToOne, Fine ya da VeryFine."))
        {
            Instance = this;
        }

        public void RaiseUpgraded(string input, string output, params object[] values)
        {
            RaiseFor(x => ZNames.Same(x, input) || ZNames.Same(x, output), values);
        }
    }

    public sealed class ZCraftedEvent : ZSimpleEvent
    {
        public static ZCraftedEvent Instance { get; private set; }

        public ZCraftedEvent() : base(new ZEventDef
        {
            Id = "Scp914.Crafted", Category = ZCategories.Scp914,
            Title = new ZText("Recipe used in SCP-914", "SCP-914'te tarif kullanılınca"),
            Sentence = new ZText("When a 914 recipe is used", "Bir 914 tarifi kullanılınca"),
            Help = new ZText("Runs when SCP-914 handled an item with one of your recipes instead of its own rules. 'player' is empty for an item that lay on the ground.",
                "SCP-914 bir eşyayı kendi kuralları yerine senin tariflerinden biriyle işleyince çalışır. Yerdeki eşyalarda 'player' boştur."),
            Keywords = "914 recipe craft tarif",
            Values =
            {
                new ZValueDef { Name = "player", Type = "Player", Help = new ZText("The player whose item it was, empty for an item on the ground.", "Eşyası işlenen oyuncu, yerdeki eşyalarda boş.") },
                new ZValueDef { Name = "input", Type = "text", Help = new ZText("What went in: a custom id or an item type.", "Giren şey: özel eşya kimliği ya da eşya tipi.") },
                new ZValueDef { Name = "output", Type = "text", Help = new ZText("What came out: a custom id, an item type, Same or None.", "Çıkan şey: özel eşya kimliği, eşya tipi, Same ya da None.") },
                new ZValueDef { Name = "recipe", Type = "text", Help = new ZText("Id of the recipe.", "Tarifin kimliği.") },
                new ZValueDef { Name = "setting", Type = "text", Help = new ZText("The knob setting.", "Düğme ayarı.") },
            },
        })
        {
            Instance = this;
        }

        public void Raise(object player, string input, string output, string recipe, string setting)
        {
            if (HasListeners)
                Fire(null, "player", player, "input", input, "output", output, "recipe", recipe, "setting", setting);
        }
    }
}
