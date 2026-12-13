using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using LabApi.Features.Wrappers;
using MapGeneration;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ZamertNext.Library
{
    [ZLibrary(ZCategories.Room)]
    public static class RoomActions
    {
        private const string RoomsHelp = "Use roomNamed(name), roomsInZone(zone), roomAt(position), randomRoom() or allRooms to choose them.";
        private const string RoomsHelpTr = "Seçmek için roomNamed(isim), roomsInZone(bölge), roomAt(konum), randomRoom() ya da allRooms kullan.";

        private static readonly FieldInfo FlickerTime = typeof(RoomLightController).GetField("_flickerDuration", BindingFlags.Instance | BindingFlags.NonPublic);

        [ZFunction("A room by its name, for example roomNamed(Hcz096). When the name exists several times, one of them. Empty when this map has none.", "İsmiyle bir oda, örneğin roomNamed(Hcz096). İsim birden çok varsa onlardan biri. Bu haritada yoksa boş.")]
        public static Room RoomNamed(RoomName name) => ZPlaces.FindRoom(name.ToString());

        [ZFunction("Every room with this name.", "Bu isimdeki bütün odalar.")]
        public static List<Room> RoomsNamed(RoomName name) => FacilityTools.Alive(Room.List.ToArray()).Where(x => x.Name == name).ToList();

        [ZFunction("Every room of a zone, for example roomsInZone(LightContainment).", "Bir bölgedeki bütün odalar, örneğin roomsInZone(LightContainment).")]
        public static List<Room> RoomsInZone(FacilityZone zone) => FacilityTools.Alive(Room.List.ToArray()).Where(x => x.Zone == zone).ToList();

        [ZFunction("A random room, of a zone if you name one. Empty when there is none.", "Rastgele bir oda, bölge verirsen o bölgeden. Yoksa boş.")]
        public static Room RandomRoom(FacilityZone zone = FacilityZone.None)
        {
            List<Room> rooms = zone == FacilityZone.None ? FacilityTools.Alive(Room.List.ToArray()) : RoomsInZone(zone);
            return rooms.Count == 0 ? null : rooms[Random.Range(0, rooms.Count)];
        }

        [ZFunction("The room a position is in. Empty outside of every room.", "Bir konumun içinde olduğu oda. Hiçbir odanın içinde değilse boş.")]
        public static Room RoomAt(Vector3 position) => Room.TryGetRoomAtPosition(position, out Room room) && !room.IsDestroyed ? room : null;

        [ZGlobal("allRooms", "Every room of the facility.", "Tesisteki bütün odalar.")]
        public static List<Room> AllRooms() => FacilityTools.Alive(Room.List.ToArray());

        [ZAction("room.lightsoff", "Turn the lights off", "Işıkları söndür",
            Sentence = "Turn off the lights of {rooms} for {seconds} seconds", SentenceTr = "{rooms}: ışıklarını {seconds} saniye söndür",
            Help = RoomsHelp + " Seconds 0 keeps them off until you turn them on.", HelpTr = RoomsHelpTr + " Saniye 0 olursa sen yakana kadar sönük kalır.",
            Keywords = "light dark lamp off ışık karanlık söndür")]
        public static void LightsOff(ZContext context,
            [ZParam("Rooms", "Odalar")] List<Room> rooms,
            [ZParam("Seconds", "Saniye", Min = 0)] float seconds = 0f)
        {
            List<LightsController> lights = LightsOf(rooms);
            int[] claims = new int[lights.Count];
            for (int i = 0; i < lights.Count; i++)
            {
                StopFlicker(lights[i]);
                lights[i].LightsEnabled = false;
                claims[i] = FacilityTools.Claim(lights[i]);
            }

            if (seconds > 0f && lights.Count > 0)
                FacilityTools.After(context, seconds, () =>
                {
                    for (int i = 0; i < lights.Count; i++)
                        if (lights[i].Base != null && FacilityTools.Holds(lights[i], claims[i]))
                            lights[i].LightsEnabled = true;
                });
        }

        [ZAction("room.lightson", "Turn the lights on", "Işıkları yak",
            Sentence = "Turn on the lights of {rooms}", SentenceTr = "{rooms}: ışıklarını yak",
            Help = RoomsHelp, HelpTr = RoomsHelpTr, Keywords = "light lamp on ışık yak")]
        public static void LightsOn([ZParam("Rooms", "Odalar")] List<Room> rooms)
        {
            foreach (LightsController light in LightsOf(rooms))
            {
                FacilityTools.Claim(light);
                light.LightsEnabled = true;
            }
        }

        [ZAction("room.lightcolor", "Change the colour of the lights", "Işıkların rengini değiştir",
            Sentence = "Make the lights of {rooms} {color}", SentenceTr = "{rooms}: ışıklarını {color} yap",
            Help = RoomsHelp, HelpTr = RoomsHelpTr, Keywords = "light colour color ışık renk")]
        public static void LightColor([ZParam("Rooms", "Odalar")] List<Room> rooms,
            [ZParam("Colour", "Renk")] Color color)
        {
            foreach (LightsController light in LightsOf(rooms))
                light.OverrideLightsColor = new Color(color.r, color.g, color.b, 1f);
        }

        [ZAction("room.lightnormal", "Give the lights their normal colour back", "Işıkların normal rengini geri ver",
            Sentence = "Give the lights of {rooms} their normal colour back", SentenceTr = "{rooms}: ışıklarına normal rengini geri ver",
            Help = RoomsHelp, HelpTr = RoomsHelpTr, Keywords = "light colour color reset ışık renk normal")]
        public static void LightNormal([ZParam("Rooms", "Odalar")] List<Room> rooms)
        {
            foreach (LightsController light in LightsOf(rooms))
                light.OverrideLightsColor = Color.clear;
        }

        [ZAction("room.flicker", "Flicker the lights", "Işıkları titret",
            Sentence = "Flicker the lights of {rooms} for {seconds} seconds", SentenceTr = "{rooms}: ışıklarını {seconds} saniye titret",
            Help = RoomsHelp + " The lights flicker out, stay dark for that long and flicker back on by themselves.",
            HelpTr = RoomsHelpTr + " Işıklar titreyerek söner, o kadar süre karanlık kalır ve titreyerek kendiliğinden geri yanar.",
            Keywords = "light flicker blink ışık titre")]
        public static void Flicker([ZParam("Rooms", "Odalar")] List<Room> rooms,
            [ZParam("Seconds", "Saniye", Min = 0.1)] float seconds = 2f)
        {
            foreach (LightsController light in LightsOf(rooms))
            {
                FacilityTools.Claim(light);
                light.FlickerLights(Mathf.Max(0.1f, seconds));
            }
        }

        [ZAction("room.lockdown", "Lock down rooms", "Odaları kapat ve kilitle",
            Sentence = "Close and lock the doors of {rooms} for {seconds} seconds", SentenceTr = "{rooms}: kapılarını {seconds} saniye kapat ve kilitle",
            Help = RoomsHelp + " Nobody can use the doors or elevators of the room meanwhile. Seconds 0 keeps them locked until you unlock them with 'Unlock doors'.",
            HelpTr = RoomsHelpTr + " Bu sırada odanın kapıları ve asansörleri kullanılamaz. Saniye 0 olursa kapılar 'Kapıların kilidini aç' ile açılana kadar kilitli kalır.",
            Keywords = "room lockdown lock close seal oda kilit kapat")]
        public static void Lockdown(ZContext context,
            [ZParam("Rooms", "Odalar")] List<Room> rooms,
            [ZParam("Seconds", "Saniye", Min = 0)] float seconds = 10f)
        {
            List<Door> doors = new List<Door>();
            foreach (Room room in FacilityTools.Alive(rooms))
                foreach (Door door in FacilityTools.Alive(room.Doors))
                    if (!doors.Contains(door))
                        doors.Add(door);

            DoorActions.Lock(context, doors, seconds, "closed");
        }

        private static void StopFlicker(LightsController light) => FlickerTime?.SetValue(light.Base, 0f);

        private static List<LightsController> LightsOf(IEnumerable<Room> rooms)
        {
            List<LightsController> lights = new List<LightsController>();
            foreach (Room room in FacilityTools.Alive(rooms))
                foreach (LightsController light in room.AllLightControllers)
                    if (light != null && light.Base != null && !lights.Contains(light))
                        lights.Add(light);
            return lights;
        }
    }
}
