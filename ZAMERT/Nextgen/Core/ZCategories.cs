using System.Collections.Generic;

namespace ZamertNext
{
    public static class ZCategories
    {
        public const string Flow = "flow";
        public const string Data = "data";
        public const string Event = "event";
        public const string Object = "object";
        public const string Player = "player";
        public const string Inventory = "inventory";
        public const string Effects = "effects";
        public const string Combat = "combat";
        public const string Screen = "screen";
        public const string Panel = "panel";
        public const string Audio = "audio";
        public const string Item = "item";
        public const string Role = "role";
        public const string Npc = "npc";
        public const string Command = "command";
        public const string Menu = "menu";
        public const string Zone = "zone";
        public const string Door = "door";
        public const string Room = "room";
        public const string Map = "map";
        public const string Round = "round";
        public const string Waves = "waves";
        public const string Warhead = "warhead";
        public const string Scp914 = "scp914";
        public const string Scp = "scp";
        public const string Server = "server";
        public const string Phone = "phone";
        public const string Classic = "classic";
        public const string Math = "math";
        public const string Text = "text";
        public const string List = "list";

        internal static IEnumerable<ZCategoryDef> All()
        {
            int order = 0;
            ZCategoryDef Make(string id, string en, string tr, string color, string icon)
                => new ZCategoryDef { Id = id, Title = new ZText(en, tr), Color = color, Icon = icon, Order = order++ };

            yield return Make(Flow, "Logic", "Mantık", "#5C7CFA", "d_Toggle Icon");
            yield return Make(Data, "Variables", "Değişkenler", "#F08C00", "d_ScriptableObject Icon");
            yield return Make(Event, "This event", "Bu olay", "#E03131", "d_EventSystem Icon");
            yield return Make(Object, "Map objects", "Harita objeleri", "#12B886", "d_GameObject Icon");
            yield return Make(Player, "Players", "Oyuncular", "#4263EB", "d_Avatar Icon");
            yield return Make(Inventory, "Inventory", "Envanter", "#7048E8", "d_Folder Icon");
            yield return Make(Effects, "Status effects", "Durum etkileri", "#AE3EC9", "d_ParticleSystem Icon");
            yield return Make(Combat, "Damage and explosions", "Hasar ve patlamalar", "#C92A2A", "d_Rigidbody Icon");
            yield return Make(Screen, "Messages and HUD", "Mesajlar ve HUD", "#1098AD", "d_Text Icon");
            yield return Make(Panel, "Panels on the screen", "Ekran panelleri", "#0B7285", "d_RectTransform Icon");
            yield return Make(Audio, "Sound", "Ses", "#0CA678", "d_AudioSource Icon");
            yield return Make(Item, "Items and pickups", "Eşyalar", "#9C36B5", "d_Prefab Icon");
            yield return Make(Role, "Roles", "Roller", "#364FC7", "d_AvatarMask Icon");
            yield return Make(Npc, "NPCs", "NPC'ler", "#2B8A3E", "d_NavMeshAgent Icon");
            yield return Make(Command, "Commands", "Komutlar", "#495057", "d_TextAsset Icon");
            yield return Make(Menu, "Settings menu and keys", "Ayar menüsü ve tuşlar", "#862E9C", "d_SettingsIcon");
            yield return Make(Zone, "Zones", "Bölgeler", "#087F5B", "d_BoxCollider Icon");
            yield return Make(Door, "Doors and elevators", "Kapılar ve asansörler", "#A61E4D", "d_SceneAsset Icon");
            yield return Make(Room, "Rooms and lights", "Odalar ve ışıklar", "#E67700", "d_Light Icon");
            yield return Make(Map, "Map and schematics", "Harita ve schematic'ler", "#2F9E44", "d_Terrain Icon");
            yield return Make(Round, "Round", "Raunt", "#D6336C", "d_PlayButton");
            yield return Make(Waves, "Respawn waves", "Takviye dalgaları", "#1864AB", "d_NetworkAnimator Icon");
            yield return Make(Warhead, "Warhead and decontamination", "Warhead ve dekontaminasyon", "#D9480F", "d_console.warnicon");
            yield return Make(Scp914, "SCP-914", "SCP-914", "#5F3DC4", "d_AssemblyDefinitionAsset Icon");
            yield return Make(Scp, "SCP abilities", "SCP yetenekleri", "#862E2E", "d_console.erroricon");
            yield return Make(Server, "Server", "Sunucu", "#343A40", "d_CloudConnect");
            yield return Make(Phone, "Phones and recordings", "Telefonlar ve ses kayıtları", "#5C940D", "d_AudioMixerGroup Icon");
            yield return Make(Classic, "Classic ZAMERT components", "Klasik ZAMERT bileşenleri", "#868E96", "d_cs Script Icon");
            yield return Make(Math, "Numbers", "Sayılar", "#F59F00", "d_Grid Icon");
            yield return Make(Text, "Texts", "Yazılar", "#15AABF", "d_Font Icon");
            yield return Make(List, "Lists", "Listeler", "#82C91E", "d_VerticalLayoutGroup Icon");
        }

        internal static string ForEvents(string labApiGroup)
        {
            switch (labApiGroup)
            {
                case "Player": return Player;
                case "Server": return Server;
                case "Warhead": return Warhead;
                case "Scp914": return Scp914;
                case "Objective": return Round;
                default: return Scp;
            }
        }
    }
}
