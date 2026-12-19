using System;
using System.Collections.Generic;
using System.Linq;
using InventorySystem.Items.Pickups;
using LabApi.Events.Arguments.ServerEvents;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using MapGeneration.Distributors;
using UnityEngine;
using LabScp914 = LabApi.Features.Wrappers.Scp914Room;
using LockerChamber = LabApi.Features.Wrappers.LockerChamber;
using Locker = LabApi.Features.Wrappers.Locker;

namespace ZamertNext.Library
{
    [ZLibrary(ZCategories.Map)]
    public static class MachineActions
    {
        [ZGlobal("allTeslas", "Every tesla gate of the facility.", "Tesisteki bütün tesla kapıları.")]
        public static List<Tesla> AllTeslas() => Tesla.List.Where(x => x != null && x.Base != null).ToList();

        [ZFunction("The tesla gates of a room.", "Bir odadaki tesla kapıları.")]
        public static List<Tesla> TeslasIn(Room room) => room == null || room.IsDestroyed ? new List<Tesla>() : AllTeslas().Where(x => x.Room == room).ToList();

        [ZGlobal("allGenerators", "Every generator of the facility.", "Tesisteki bütün jeneratörler.")]
        public static List<Generator> AllGenerators() => Generator.List.Where(x => x != null && x.Base != null).ToList();

        [ZFunction("The generators of a room.", "Bir odadaki jeneratörler.")]
        public static List<Generator> GeneratorsIn(Room room) => room == null || room.IsDestroyed ? new List<Generator>() : AllGenerators().Where(x => x.Room == room).ToList();

        [ZGlobal("allLockers", "Every locker of the facility.", "Tesisteki bütün dolaplar.")]
        public static List<Locker> AllLockers() => Locker.List.Where(x => x != null && x.Base != null).ToList();

        [ZFunction("The lockers of a room.", "Bir odadaki dolaplar.")]
        public static List<Locker> LockersIn(Room room) => room == null || room.IsDestroyed ? new List<Locker>() : AllLockers().Where(x => x.Room == room).ToList();

        [ZGlobal("allWorkstations", "Every weapon workstation of the facility.", "Tesisteki bütün silah tezgahları.")]
        public static List<Workstation> AllWorkstations() => Workstation.List.Where(x => x != null && x.BaseController != null).ToList();

        [ZFunction("The weapon workstations of a room.", "Bir odadaki silah tezgahları.")]
        public static List<Workstation> WorkstationsIn(Room room) => room == null || room.IsDestroyed ? new List<Workstation>() : AllWorkstations().Where(x => x.Room == room).ToList();

        [ZAction("scp914.start", "Start SCP-914", "SCP-914'ü çalıştır",
            Category = ZCategories.Scp914,
            Sentence = "Turn SCP-914 on", SentenceTr = "SCP-914'ü çalıştır",
            Help = "Upgrades what lies in the intake chamber, just as if a player had turned the key. Nothing happens while it is already working.",
            HelpTr = "Giriş odasındaki eşyaları, bir oyuncu anahtarı çevirmiş gibi dönüştürür. Zaten çalışırken bir şey olmaz.",
            Keywords = "scp914 914 start activate çalıştır")]
        public static void Start914(ZContext context)
        {
            if (global::Scp914.Scp914Controller.Singleton != null && !LabScp914.IsUpgrading)
                LabScp914.Interact(global::Scp914.Scp914InteractCode.Activate, context.Player);
        }

        [ZAction("scp914.knob", "Turn the SCP-914 knob", "SCP-914 düğmesini çevir",
            Category = ZCategories.Scp914,
            Sentence = "Set the SCP-914 knob to {setting}", SentenceTr = "SCP-914 düğmesini {setting} konumuna getir",
            Help = "Rough ruins things, Very fine makes them the best.", HelpTr = "Rough eşyaları bozar, Very fine en iyi hale getirir.",
            Keywords = "scp914 914 knob setting düğme ayar")]
        public static void Knob([ZParam("Setting", "Ayar")] global::Scp914.Scp914KnobSetting setting)
        {
            if (global::Scp914.Scp914Controller.Singleton == null || LabScp914.KnobSetting == setting)
                return;
            LabScp914.KnobSetting = setting;
            LabScp914.PlaySound(global::Scp914.Scp914Sound.KnobChange);
        }

        [ZAction("tesla.off", "Switch tesla gates off", "Tesla kapılarını kapat",
            Sentence = "Switch off {gates} for {seconds} seconds", SentenceTr = "{gates} tesla kapılarını {seconds} saniye kapat",
            Help = "A switched off gate does not shock anybody. Seconds 0 keeps it off until you switch it on. Leave the gates empty to switch off all of them.",
            HelpTr = "Kapalı tesla kimseyi çarpmaz. Saniye 0 olursa sen açana kadar kapalı kalır. Kapıları boş bırakırsan hepsi kapanır.",
            Keywords = "tesla gate off disable kapı kapat")]
        public static void TeslaOff(
            [ZParam("Gates", "Kapılar", Default = "allTeslas")] List<Tesla> gates,
            [ZParam("Seconds", "Saniye", Min = 0)] float seconds = 0f)
        {
            foreach (Tesla gate in FacilityTools.Copy(gates))
                if (gate != null && gate.Base != null)
                    gate.InactiveTime = seconds > 0f ? seconds : 1e9f;
        }

        [ZAction("tesla.on", "Switch tesla gates on", "Tesla kapılarını aç",
            Sentence = "Switch on {gates}", SentenceTr = "{gates} tesla kapılarını aç",
            Help = "Undoes 'Switch tesla gates off'. Leave the gates empty to switch on all of them.", HelpTr = "'Tesla kapılarını kapat'ı geri alır. Kapıları boş bırakırsan hepsi açılır.",
            Keywords = "tesla gate on enable kapı aç")]
        public static void TeslaOn([ZParam("Gates", "Kapılar", Default = "allTeslas")] List<Tesla> gates)
        {
            foreach (Tesla gate in FacilityTools.Copy(gates))
                if (gate != null && gate.Base != null)
                    gate.InactiveTime = 0f;
        }

        [ZAction("tesla.trigger", "Shock with tesla gates", "Tesla kapılarını çalıştır",
            Sentence = "Make {gates} shock now", SentenceTr = "{gates} tesla kapıları şimdi çarpsın",
            Help = "Plays the shock once. Whoever stands close to the gate is hurt as usual. Leave the gates empty to use all of them.",
            HelpTr = "Çarpmayı bir kez oynatır. Kapıya yakın duran herkes her zamanki gibi zarar görür. Kapıları boş bırakırsan hepsi çalışır.",
            Keywords = "tesla gate shock trigger çarp")]
        public static void TeslaTrigger([ZParam("Gates", "Kapılar", Default = "allTeslas")] List<Tesla> gates)
        {
            foreach (Tesla gate in FacilityTools.Copy(gates))
                if (gate != null && gate.Base != null)
                    gate.Trigger();
        }

        [ZAction("generator.open", "Open or close generator covers", "Jeneratör kapaklarını aç ya da kapat",
            Sentence = "Generators {generators}: cover open {open}", SentenceTr = "{generators}: kapak açık {open}",
            Help = "Use generatorsIn(room) or allGenerators to choose them.", HelpTr = "Seçmek için generatorsIn(oda) ya da allGenerators kullan.",
            Keywords = "generator open close cover jeneratör kapak")]
        public static void GeneratorOpen([ZParam("Generators", "Jeneratörler")] List<Generator> generators,
            [ZParam("Open", "Açık")] bool open = true)
        {
            foreach (Generator generator in FacilityTools.Copy(generators))
                if (generator != null && generator.Base != null)
                    generator.IsOpen = open;
        }

        [ZAction("generator.unlock", "Unlock or lock generators", "Jeneratörlerin kilidini aç ya da kilitle",
            Sentence = "Generators {generators}: unlocked {unlocked}", SentenceTr = "{generators}: kilidi açık {unlocked}",
            Help = "A locked generator needs a keycard before players can open it.", HelpTr = "Kilitli jeneratörü açmak için oyuncuların kart göstermesi gerekir.",
            Keywords = "generator unlock lock jeneratör kilit")]
        public static void GeneratorUnlock([ZParam("Generators", "Jeneratörler")] List<Generator> generators,
            [ZParam("Unlocked", "Kilidi açık")] bool unlocked = true)
        {
            foreach (Generator generator in FacilityTools.Copy(generators))
                if (generator != null && generator.Base != null)
                    generator.IsUnlocked = unlocked;
        }

        [ZAction("generator.activate", "Switch generators on or off", "Jeneratörleri çalıştır ya da durdur",
            Sentence = "Generators {generators}: running {active}", SentenceTr = "{generators}: çalışıyor {active}",
            Help = "A generator that is switched on counts as done at once. Switching it off puts its progress back to the start.",
            HelpTr = "Çalıştırılan jeneratör hemen tamamlanmış sayılır. Durdurulursa ilerlemesi baştan başlar.",
            Keywords = "generator activate engage jeneratör çalıştır")]
        public static void GeneratorActivate([ZParam("Generators", "Jeneratörler")] List<Generator> generators,
            [ZParam("Running", "Çalışıyor")] bool active = true)
        {
            foreach (Generator generator in FacilityTools.Copy(generators))
            {
                if (generator == null || generator.Base == null || generator.Engaged == active)
                    continue;

                generator.Activating = false;
                generator.Engaged = active;
                generator.RemainingTime = active ? (short)0 : (short)Mathf.Clamp(Mathf.CeilToInt(generator.TotalActivationTime), 0, short.MaxValue);
                if (active)
                    ServerEvents.OnGeneratorActivated(new GeneratorActivatedEventArgs(generator.Base));
            }
        }

        [ZAction("generator.seconds", "Change the time a generator still needs", "Jeneratörün kalan süresini değiştir",
            Sentence = "Generators {generators} still need {seconds} seconds", SentenceTr = "{generators}: tamamlanmasına {seconds} saniye kalsın",
            Help = "The generator counts down while somebody is working on it and goes back up while nobody is. Read the time left with generator.RemainingTime.",
            HelpTr = "Jeneratör, biri üzerinde çalışırken geri sayar, kimse çalışmazken süre yeniden artar. Kalan süreyi generator.RemainingTime ile okuyabilirsin.",
            Keywords = "generator time seconds left remaining jeneratör süre kalan")]
        public static void GeneratorSeconds([ZParam("Generators", "Jeneratörler")] List<Generator> generators,
            [ZParam("Seconds", "Saniye", Min = 0)] float seconds = 60f)
        {
            foreach (Generator generator in FacilityTools.Copy(generators))
                if (generator != null && generator.Base != null && !generator.Engaged)
                    generator.RemainingTime = (short)Mathf.Clamp(Mathf.CeilToInt(seconds), 0, short.MaxValue);
        }

        [ZAction("locker.open", "Open or close lockers", "Dolapları aç ya da kapat",
            Sentence = "Lockers {lockers}: open {open}", SentenceTr = "{lockers}: açık {open}",
            Help = "Opens or closes every drawer of the locker. Use lockersIn(room) or allLockers to choose them.", HelpTr = "Dolabın bütün gözlerini açar ya da kapatır. Seçmek için lockersIn(oda) ya da allLockers kullan.",
            Keywords = "locker open close dolap aç kapat")]
        public static void LockerOpen([ZParam("Lockers", "Dolaplar")] List<Locker> lockers,
            [ZParam("Open", "Açık")] bool open = true)
        {
            foreach (Locker locker in FacilityTools.Copy(lockers))
            {
                if (locker == null || locker.Base == null)
                    continue;
                if (open)
                    locker.OpenAllChambers();
                else
                    locker.CloseAllChambers();
            }
        }

        [ZAction("locker.fill", "Fill lockers", "Dolapları doldur",
            Sentence = "Fill {lockers} with their loot", SentenceTr = "{lockers}: kendi eşyalarıyla doldur",
            Help = "Puts the items this kind of locker normally has into every empty drawer, also after the loot of the round is used up. Drawers that already have something are left alone.",
            HelpTr = "Bu tür dolabın normalde sahip olduğu eşyaları boş gözlere koyar, raundun eşyaları tükenmiş olsa bile. Dolu gözlere dokunulmaz.",
            Keywords = "locker fill loot refill dolap doldur")]
        public static void LockerFill([ZParam("Lockers", "Dolaplar")] List<Locker> lockers)
        {
            foreach (Locker locker in FacilityTools.Copy(lockers))
                if (locker.Base != null)
                    Refill(locker);
        }

        private static void Refill(Locker locker)
        {
            LockerLoot[] loot = locker.Base.Loot ?? new LockerLoot[0];
            int[] uses = loot.Select(x => x.RemainingUses).ToArray();
            foreach (LockerChamber chamber in locker.Chambers)
            {
                if (chamber?.Base == null)
                    continue;

                chamber.Base.Content.RemoveAll(x => x == null);
                chamber.Base.ToBeSpawned.RemoveAll(x => x == null || x.netId != 0);
                if (chamber.Base.Content.Count > 0)
                    continue;

                foreach (LockerLoot entry in loot)
                    entry.RemainingUses = Math.Max(1, entry.RemainingUses);
                chamber.Fill();
                if (chamber.IsOpen)
                    Release(chamber);
                else
                    chamber.Base.WasEverOpened = false;
            }

            for (int i = 0; i < loot.Length; i++)
                loot[i].RemainingUses = uses[i];
        }

        private static void Release(LockerChamber chamber)
        {
            foreach (ItemPickupBase item in chamber.Base.Content)
            {
                if (item.netId == 0)
                    ItemDistributor.SpawnPickup(item);
                PickupSyncInfo info = item.Info;
                info.Locked = false;
                item.NetworkInfo = info;
            }

            chamber.Base.ToBeSpawned.Clear();
        }

        [ZAction("workstation.power", "Switch weapon workstations on or off", "Silah tezgahlarını aç ya da kapat",
            Sentence = "Workstations {workstations}: switched on {on}", SentenceTr = "{workstations} tezgahları: açık {on}",
            Help = "Use workstationsIn(room) or allWorkstations to choose them.", HelpTr = "Seçmek için workstationsIn(oda) ya da allWorkstations kullan.",
            Keywords = "workstation weapon attachments power tezgah silah")]
        public static void WorkstationPower([ZParam("Workstations", "Tezgahlar")] List<Workstation> workstations,
            [ZParam("On", "Açık")] bool on = true)
        {
            foreach (Workstation workstation in FacilityTools.Copy(workstations))
                if (workstation != null && workstation.BaseController != null)
                    workstation.Status = on ? InventorySystem.Items.Firearms.Attachments.WorkstationController.WorkstationStatus.Online : InventorySystem.Items.Firearms.Attachments.WorkstationController.WorkstationStatus.Offline;
        }
    }
}
