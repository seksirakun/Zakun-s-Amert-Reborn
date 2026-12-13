using System;
using System.Collections.Generic;
using System.Linq;
using AdminToys;
using Interactables.Interobjects.DoorUtils;
using LabApi.Features.Wrappers;
using MapGeneration;
using Mirror;
using UnityEngine;
using ZamertNext.Features;
using LightSourceToy = AdminToys.LightSourceToy;
using PrimitiveObjectToy = AdminToys.PrimitiveObjectToy;
using TextToy = AdminToys.TextToy;

namespace ZamertNext.Library
{
    [ZLibrary(ZCategories.Object)]
    public static class ObjectActions
    {
        private const string WorldOrSelf = "world=World=Dünya|self=Own direction=Kendi yönü";
        private const string WorldOrParent = "world=World=Dünya|local=Inside its parent=Üst objeye göre";

        internal static Vector3 Safe(Vector3 value, float limit = 100000f)
        {
            return new Vector3(Safe(value.x, limit), Safe(value.y, limit), Safe(value.z, limit));
        }

        internal static float Safe(float value, float limit = 100000f)
        {
            return float.IsNaN(value) ? 0f : Mathf.Clamp(value, -limit, limit);
        }

        internal static Quaternion Rotation(object value, bool local = false)
        {
            switch (value)
            {
                case null: return Quaternion.identity;
                case Vector3 _:
                case string _: return Quaternion.Euler(Safe(ZValues.ToVector(value), 36000f));
                case Player player: return player.IsDestroyed ? Quaternion.identity : Quaternion.Euler(0f, player.LookRotation.y, 0f);
                case List<object> list: return list.Count > 0 ? Rotation(list[0], local) : Quaternion.identity;
                default:
                    ZObject found = ZValues.ToSceneObject(value);
                    if (found == null)
                        return Quaternion.identity;
                    return local ? found.Transform.localRotation : found.Transform.rotation;
            }
        }

        private static ZWait Run(ZContext context, ZObject target, Motion motion, bool wait)
        {
            if (target.GameObject.GetComponent<RoomIdentifier>() != null)
            {
                context.Report(ZText.Pick("The rooms of the facility cannot be changed this way.", "Tesisin odaları bu şekilde değiştirilemez."));
                return ZWait.None;
            }

            motion.Project = context.Project;
            motion.Target = target;
            ObjectMotion.Start(motion);
            return wait && !motion.Done ? ZWait.Until(() => motion.Done) : ZWait.None;
        }

        private static float Duration(float seconds) => Mathf.Clamp(float.IsNaN(seconds) ? 0f : seconds, 0f, 86400f);

        private static string Easing(string easing)
        {
            string name = (easing ?? string.Empty).Trim().ToLowerInvariant();
            return name == "linear" || name == "bounce" || name == "elastic" ? name : "smooth";
        }

        private static T[] Parts<T>(ZContext context, ZObject target, string en, string tr) where T : Component
        {
            T[] found = target.GameObject.GetComponentsInChildren<T>(true);
            if (found.Length == 0)
            {
                ZText rest = new ZText(en, tr);
                context.Report(ZText.Pick(ZText.F("'{0}' {1}", target.Name, rest), ZText.FTr("'{0}' {1}", target.Name, rest)));
            }
            return found;
        }

        [ZAction("object.moveby", "Move an object by", "Objeyi kaydır", Waits = true,
            Sentence = "Move {target} by {offset} over {seconds} seconds", SentenceTr = "{target}: {seconds} saniyede {offset} kadar kaydır",
            Help = "Slides the object by this many metres. 'Own direction' measures along where the object faces. A new move replaces the one that is running; what is inside the object moves along.",
            HelpTr = "Objeyi bu kadar metre kaydırır. 'Kendi yönü' objenin baktığı yöne göre ölçer. Yeni bir kaydırma çalışanın yerini alır; objenin içindekiler onunla gider.",
            Keywords = "slide translate position hareket taşı kaydır")]
        public static ZWait MoveBy(ZContext context,
            [ZParam("Object", "Obje", Default = "this")] ZObject target,
            [ZParam("Offset", "Kaydırma", Help = "Metres: sideways, up, forwards.", HelpTr = "Metre: yana, yukarı, ileri.")] Vector3 offset,
            [ZParam("Seconds", "Saniye", Min = 0)] float seconds = 1f,
            [ZParam("Movement", "Hareket biçimi", Choices = ZEasing.Choices)] string easing = "smooth",
            [ZParam("Wait until done", "Bitene kadar bekle")] bool wait = false,
            [ZParam("Measured in", "Ölçü yönü", Choices = WorldOrSelf)] string space = "world")
        {
            if (target == null)
                return ZWait.None;
            Transform transform = target.Transform;
            Vector3 step = Safe(offset);
            return Run(context, target, new MoveMotion
            {
                Kind = "position", Announce = true, Seconds = Duration(seconds), Easing = Easing(easing),
                From = transform.position, To = transform.position + (ZNames.Same(space, "self") ? transform.rotation * step : step),
            }, wait);
        }

        [ZAction("object.moveto", "Move an object to", "Objeyi şuraya götür", Waits = true,
            Sentence = "Move {target} to {position} over {seconds} seconds", SentenceTr = "{target}: {seconds} saniyede {position} konumuna götür",
            Help = "Moves the object to a position, or to where another object, a player or a room is. 'Inside its parent' measures from the object it sits in.",
            HelpTr = "Objeyi bir konuma ya da başka bir objenin, oyuncunun, odanın bulunduğu yere götürür. 'Üst objeye göre' içinde durduğu objeden ölçer.",
            Keywords = "go teleport position hareket ışınla git")]
        public static ZWait MoveTo(ZContext context,
            [ZParam("Object", "Obje", Default = "this")] ZObject target,
            [ZParam("Position", "Konum")] Vector3 position,
            [ZParam("Seconds", "Saniye", Min = 0)] float seconds = 1f,
            [ZParam("Movement", "Hareket biçimi", Choices = ZEasing.Choices)] string easing = "smooth",
            [ZParam("Wait until done", "Bitene kadar bekle")] bool wait = false,
            [ZParam("Measured in", "Ölçü yeri", Choices = WorldOrParent)] string space = "world")
        {
            if (target == null)
                return ZWait.None;
            bool local = ZNames.Same(space, "local");
            Transform transform = target.Transform;
            return Run(context, target, new MoveMotion
            {
                Kind = "position", Announce = true, Seconds = Duration(seconds), Easing = Easing(easing), Local = local,
                From = local ? transform.localPosition : transform.position, To = Safe(position),
            }, wait);
        }

        [ZAction("object.travel", "Move along points", "Noktalar boyunca git", Waits = true,
            Sentence = "Move {target} along {points} at {speed} metres per second", SentenceTr = "{target}: {points} boyunca saniyede {speed} metre hızla götür",
            Help = "Goes to the first point, then the next, and so on. Points can be positions, objects or players: [point(\"a\"), point(\"b\")]. 'Loop' starts again, 'back and forth' turns around at the end. Waiting only makes sense for 'once'.",
            HelpTr = "Önce ilk noktaya, sonra sıradakine gider. Noktalar konum, obje ya da oyuncu olabilir: [point(\"a\"), point(\"b\")]. 'Döngü' baştan başlar, 'Gidip gel' sonda geri döner. Beklemek sadece 'Bir kez' için anlamlı.",
            Keywords = "path patrol route waypoint yol devriye rota")]
        public static ZWait Travel(ZContext context,
            [ZParam("Object", "Obje", Default = "this")] ZObject target,
            [ZParam("Points", "Noktalar")] List<object> points,
            [ZParam("Speed (metres per second)", "Hız (saniyede metre)", Min = 0.01)] float speed = 2f,
            [ZParam("When it reaches the end", "Sona gelince", Choices = "once=Stop=Dur|loop=Start again=Baştan başla|pingpong=Go back and forth=Gidip gel")] string mode = "once",
            [ZParam("Face the way it goes", "Gittiği yöne baksın")] bool face = false,
            [ZParam("Wait until done", "Bitene kadar bekle")] bool wait = false)
        {
            if (target == null)
                return ZWait.None;
            List<object> path = (points ?? new List<object>()).Where(x => x != null && ZValues.Alive(x)).ToList();
            if (path.Count == 0)
            {
                context.Report(ZText.Pick("There are no points to travel along.", "Gidilecek nokta yok."));
                return ZWait.None;
            }

            string kind = ZNames.Same(mode, "loop") ? "loop" : ZNames.Same(mode, "pingpong") ? "pingpong" : "once";
            return Run(context, target, new TravelMotion { Kind = "position", Announce = kind == "once", Points = path, Speed = Mathf.Clamp(speed, 0.01f, 10000f), Mode = kind, Face = face }, wait && kind == "once");
        }

        [ZAction("object.attach", "Attach to a player or object", "Bir oyuncuya ya da objeye bağla",
            Sentence = "Attach {target} to {leader}, {offset} away", SentenceTr = "{target}: {leader} üzerine, {offset} farkla bağla",
            Help = "The object follows the player or object around, at this distance. 'Turn with it' also turns the offset and the object when the leader turns. It lets go when the player dies or leaves.",
            HelpTr = "Obje, oyuncuyu ya da objeyi bu uzaklıkta takip eder. 'Onunla dönsün' lider dönünce objeyi ve farkı da döndürür. Oyuncu ölünce ya da çıkınca bırakır.",
            Keywords = "follow parent glue takip bağla yapıştır")]
        public static void Attach(ZContext context,
            [ZParam("Object", "Obje", Default = "this")] ZObject target,
            [ZParam("To", "Şuna")] object leader,
            [ZParam("Offset", "Fark", Help = "Metres from the leader.", HelpTr = "Liderden metre cinsinden fark.", Default = "vec(0, 0, 0)")] Vector3 offset,
            [ZParam("Turn with it", "Onunla dönsün")] bool turnWith = false)
        {
            if (target == null)
                return;

            object found = leader is List<object> several ? several.FirstOrDefault() : leader;
            if (found != null && !(found is Player))
                found = ZValues.ToSceneObject(found);
            if (found is ZObject body && body.Exists && ReferenceHub.TryGetHub(body.GameObject, out ReferenceHub hub))
                found = Player.Get(hub);

            if (found == null || found is ZObject self && self.Equals(target))
            {
                context.Report(ZText.Pick("There is nothing to attach to.", "Bağlanacak bir şey yok."));
                return;
            }

            if (found is ZObject scene && Circles(scene, target))
            {
                context.Report(ZText.Pick(ZText.F("'{0}' would end up following itself.", target.Name), ZText.FTr("'{0}' sonunda kendini takip etmiş olur.", target.Name)));
                return;
            }

            FollowMotion motion = new FollowMotion { Kind = "position", Leader = found, Offset = Safe(offset), TurnWith = turnWith };
            if (!motion.TryRead(out _, out _))
                return;
            Run(context, target, motion, false);
        }

        private static bool Circles(ZObject leader, ZObject target)
        {
            ZObject current = leader;
            for (int step = 0; step < 32 && current != null; step++)
            {
                if (current.Transform.IsChildOf(target.Transform))
                    return true;
                current = ObjectMotion.LeaderOf(current);
            }

            return false;
        }

        [ZAction("object.detach", "Detach from what it follows", "Takip ettiği şeyden ayır",
            Sentence = "Detach {target}", SentenceTr = "{target}: bağlantısını kopar",
            Help = "Stops the object following a player or object. It stays where it is.", HelpTr = "Objenin oyuncuyu ya da objeyi takip etmesini durdurur. Olduğu yerde kalır.")]
        public static void Detach([ZParam("Object", "Obje", Default = "this")] ZObject target)
        {
            if (target != null)
                ObjectMotion.StopWhere(target, x => x is FollowMotion);
        }

        [ZAction("object.look", "Make an object look at a player", "Obje oyuncuya baksın",
            Sentence = "Make {target} keep looking at {player}", SentenceTr = "{target}: sürekli {player} tarafına baksın",
            Help = "The front of the object (its blue arrow) keeps turning towards the player until you stop it. 'Only sideways' keeps it upright.",
            HelpTr = "Objenin ön yüzü (mavi ok) sen durdurana kadar oyuncuya döner. 'Sadece yana' objeyi dik tutar.",
            Keywords = "face turn watch bak takip")]
        public static void Look(ZContext context,
            [ZParam("Object", "Obje", Default = "this")] ZObject target,
            [ZParam("Player", "Oyuncu", Default = "player")] Player player,
            [ZParam("Only sideways", "Sadece yana")] bool sideways = true)
        {
            if (target == null || player == null)
                return;
            Run(context, target, new LookMotion { Kind = "rotation", Watched = player, Sideways = sideways }, false);
        }

        [ZAction("object.turnby", "Turn an object by", "Objeyi çevir", Waits = true,
            Sentence = "Turn {target} by {degrees} degrees over {seconds} seconds", SentenceTr = "{target}: {seconds} saniyede {degrees} derece çevir",
            Help = "Turns the object by these degrees: first is tilting up and down, second is turning left and right, third is rolling. 360 is a full turn.",
            HelpTr = "Objeyi bu derece kadar çevirir: birincisi öne-arkaya eğilme, ikincisi sağa-sola dönme, üçüncüsü yuvarlanma. 360 tam bir turdur.",
            Keywords = "rotate döndür çevir")]
        public static ZWait TurnBy(ZContext context,
            [ZParam("Object", "Obje", Default = "this")] ZObject target,
            [ZParam("Degrees", "Derece")] Vector3 degrees,
            [ZParam("Seconds", "Saniye", Min = 0)] float seconds = 1f,
            [ZParam("Movement", "Hareket biçimi", Choices = ZEasing.Choices)] string easing = "smooth",
            [ZParam("Wait until done", "Bitene kadar bekle")] bool wait = false,
            [ZParam("Measured in", "Ölçü yönü", Choices = WorldOrSelf)] string space = "self")
        {
            if (target == null)
                return ZWait.None;
            return Run(context, target, new TurnByMotion
            {
                Kind = "rotation", Seconds = Duration(seconds), Easing = Easing(easing),
                From = target.Transform.rotation, Degrees = Safe(degrees, 36000f), Self = !ZNames.Same(space, "world"),
            }, wait);
        }

        [ZAction("object.turnto", "Turn an object to", "Objeyi şu açıya çevir", Waits = true,
            Sentence = "Turn {target} to {rotation} over {seconds} seconds", SentenceTr = "{target}: {seconds} saniyede {rotation} açısına çevir",
            Help = "Turns the object to this rotation in degrees, or to the way another object, a player or a room is turned. 'Inside its parent' measures from the object it sits in.",
            HelpTr = "Objeyi derece olarak verilen açıya ya da başka bir objenin, oyuncunun, odanın döndüğü yöne çevirir. 'Üst objeye göre' içinde durduğu objeden ölçer.",
            Keywords = "rotate angle açı döndür")]
        public static ZWait TurnTo(ZContext context,
            [ZParam("Object", "Obje", Default = "this")] ZObject target,
            [ZParam("Rotation", "Açı", Type = "vector")] object rotation,
            [ZParam("Seconds", "Saniye", Min = 0)] float seconds = 1f,
            [ZParam("Movement", "Hareket biçimi", Choices = ZEasing.Choices)] string easing = "smooth",
            [ZParam("Wait until done", "Bitene kadar bekle")] bool wait = false,
            [ZParam("Measured in", "Ölçü yeri", Choices = WorldOrParent)] string space = "world")
        {
            if (target == null || rotation == null)
                return ZWait.None;
            bool local = ZNames.Same(space, "local");
            return Run(context, target, new TurnToMotion
            {
                Kind = "rotation", Seconds = Duration(seconds), Easing = Easing(easing), Local = local,
                From = local ? target.Transform.localRotation : target.Transform.rotation, To = Rotation(rotation, local),
            }, wait);
        }

        [ZAction("object.spin", "Spin an object", "Objeyi döndür",
            Sentence = "Spin {target} by {speed} degrees per second around {axis}", SentenceTr = "{target}: {axis} ekseninde saniyede {speed} derece döndür",
            Help = "Keeps turning until you stop it. A speed of 0 stops it. The axis 0, 1, 0 turns around the upright axis; use a negative speed to turn the other way.",
            HelpTr = "Sen durdurana kadar döner. Hız 0 olursa durur. 0, 1, 0 ekseni dik eksende döndürür; ters yöne çevirmek için eksi hız kullan.",
            Keywords = "rotate loop rotation döndür sürekli")]
        public static void Spin(ZContext context,
            [ZParam("Object", "Obje", Default = "this")] ZObject target,
            [ZParam("Degrees per second", "Saniyede derece")] float speed = 90f,
            [ZParam("Around", "Eksen", Default = "vec(0, 1, 0)")] Vector3 axis = default,
            [ZParam("Axis measured in", "Eksen yönü", Choices = WorldOrSelf)] string space = "self")
        {
            if (target == null)
                return;
            if (Mathf.Abs(speed) < 1e-4f || axis.sqrMagnitude < 1e-8f)
            {
                ObjectMotion.StopWhere(target, x => x is SpinMotion);
                return;
            }

            Run(context, target, new SpinMotion { Kind = "rotation", Axis = Safe(axis).normalized, DegreesPerSecond = Safe(speed, 36000f), Self = !ZNames.Same(space, "world") }, false);
        }

        [ZAction("object.resize", "Resize an object", "Objeyi boyutlandır", Waits = true,
            Sentence = "Resize {target} to {size} over {seconds} seconds", SentenceTr = "{target}: {seconds} saniyede {size} boyutuna getir",
            Help = "Changes the size of the object and of everything inside it. With 'Multiply', the numbers are used as factors of the current size: 2 makes it twice as big.",
            HelpTr = "Objenin ve içindekilerin boyutunu değiştirir. 'Çarp' açıksa sayılar mevcut boyutun katı olarak kullanılır: 2 iki katına çıkarır.",
            Keywords = "scale grow shrink büyüt küçült ölçek")]
        public static ZWait Resize(ZContext context,
            [ZParam("Object", "Obje", Default = "this")] ZObject target,
            [ZParam("Size", "Boyut", Default = "vec(1, 1, 1)")] Vector3 size,
            [ZParam("Seconds", "Saniye", Min = 0)] float seconds = 1f,
            [ZParam("Movement", "Hareket biçimi", Choices = ZEasing.Choices)] string easing = "smooth",
            [ZParam("Wait until done", "Bitene kadar bekle")] bool wait = false,
            [ZParam("Multiply the current size", "Mevcut boyutla çarp")] bool multiply = false)
        {
            if (target == null)
                return ZWait.None;
            Vector3 current = target.Transform.localScale;
            Vector3 goal = Safe(size, 10000f);
            if (multiply)
                goal = Safe(Vector3.Scale(current, goal), 10000f);
            return Run(context, target, new ResizeMotion { Kind = "scale", Seconds = Duration(seconds), Easing = Easing(easing), From = current, To = goal }, wait);
        }

        [ZAction("object.stopmoving", "Stop all movement of an object", "Objenin bütün hareketini durdur",
            Sentence = "Stop everything {target} is doing", SentenceTr = "{target}: yaptığı her şeyi durdur",
            Help = "Stops moving, turning, resizing, spinning, travelling, following, looking, blinking, painting and flickering. The object stays as it is at that moment.",
            HelpTr = "Hareket etmeyi, dönmeyi, boyutlanmayı, sürekli dönmeyi, yolculuğu, takibi, bakmayı, yanıp sönmeyi, boyanmayı ve titremeyi durdurur. Obje o anki haliyle kalır.",
            Keywords = "halt cancel freeze dur iptal")]
        public static void StopMoving([ZParam("Object", "Obje", Default = "this")] ZObject target)
        {
            if (target != null)
                ObjectMotion.StopWhere(target, x => true);
        }

        [ZAction("object.paint", "Paint an object", "Objeyi boya", Waits = true,
            Sentence = "Paint {target} {color} over {seconds} seconds", SentenceTr = "{target}: {seconds} saniyede {color} renge boya",
            Help = "Fades the colour of the object, or of everything inside it, to this colour. Lights change colour too.",
            HelpTr = "Objenin ya da içindeki her şeyin rengini bu renge doğru değiştirir. Işıkların rengi de değişir.",
            Keywords = "colour color tint renk boya")]
        public static ZWait Paint(ZContext context,
            [ZParam("Object", "Obje", Default = "this")] ZObject target,
            [ZParam("Colour", "Renk")] Color color,
            [ZParam("Seconds", "Saniye", Min = 0)] float seconds = 0f,
            [ZParam("Wait until done", "Bitene kadar bekle")] bool wait = false)
        {
            if (target == null)
                return ZWait.None;
            return Run(context, target, new PaintMotion
            {
                Kind = "color", Seconds = Duration(seconds), Easing = "linear", To = color,
                Shapes = target.GameObject.GetComponentsInChildren<PrimitiveObjectToy>(true).Where(ZVisibility.HasShape).ToArray(),
                Lights = target.GameObject.GetComponentsInChildren<LightSourceToy>(true),
            }, wait);
        }

        [ZAction("object.blink", "Make an object blink", "Obje yanıp sönsün", Waits = true,
            Sentence = "Make {target} disappear and appear {times} times", SentenceTr = "{target}: {times} kez kaybolup görünsün",
            Help = "The object disappears and appears again, each for this many seconds. 0 times goes on until you stop it. It is visible again afterwards.",
            HelpTr = "Obje kaybolup yeniden görünür; her biri bu kadar saniye sürer. 0 kez sen durdurana kadar sürer. Sonunda görünür kalır.",
            Keywords = "flash flicker blink yanıp sön")]
        public static ZWait Blink(ZContext context,
            [ZParam("Object", "Obje", Default = "this")] ZObject target,
            [ZParam("Times", "Kez", Min = 0)] int times = 3,
            [ZParam("Seconds each", "Her biri kaç saniye", Min = 0.05)] float seconds = 0.3f,
            [ZParam("Wait until done", "Bitene kadar bekle")] bool wait = false)
        {
            if (target == null)
                return ZWait.None;
            ObjectMotion.StopBelow(target, x => x is FlickerMotion);
            return Run(context, target, new BlinkMotion { Kind = "visibility", Times = Mathf.Clamp(times, 0, 100000), Interval = Mathf.Clamp(seconds, 0.05f, 3600f) }, wait && times > 0);
        }

        [ZAction("object.show", "Show an object", "Objeyi göster",
            Sentence = "Show {target}", SentenceTr = "{target}: göster",
            Help = "Makes the object and everything inside it visible again, and solid again if it was before it was hidden.",
            HelpTr = "Objeyi ve içindekileri yeniden görünür yapar; gizlenmeden önce katıysa yeniden katı olur.")]
        public static void Show([ZParam("Object", "Obje", Default = "this")] ZObject target)
        {
            if (target == null)
                return;
            SetVisible(target, true);
        }

        [ZAction("object.hide", "Hide an object", "Objeyi gizle",
            Sentence = "Hide {target}", SentenceTr = "{target}: gizle",
            Help = "Makes the object and everything inside it invisible and not solid. A hidden object cannot be used or looked at. Show brings it back.",
            HelpTr = "Objeyi ve içindekileri görünmez ve katı olmayan yapar. Gizli obje kullanılamaz, ona bakılmış sayılmaz. Göster ile geri gelir.")]
        public static void Hide([ZParam("Object", "Obje", Default = "this")] ZObject target)
        {
            if (target == null)
                return;
            SetVisible(target, false);
        }

        private static void SetVisible(ZObject target, bool visible)
        {
            ObjectMotion.StopBelow(target, x => x.Kind == "visibility" || x is FlickerMotion);
            target.Visible = visible;
        }

        [ZAction("object.solid", "Make an object solid or not", "Objeyi katı yap ya da katılığı kaldır",
            Sentence = "Make {target} solid: {solid}", SentenceTr = "{target} katı olsun: {solid}",
            Help = "Solid objects stop players and bullets; others can be walked through. Works on everything inside the object too.",
            HelpTr = "Katı objeler oyuncuları ve kurşunları durdurur; diğerlerinin içinden geçilir. Objenin içindekilerde de çalışır.")]
        public static void Solid(
            [ZParam("Object", "Obje", Default = "this")] ZObject target,
            [ZParam("Solid", "Katı", Default = "true")] bool solid = true)
        {
            if (target != null)
                target.Solid = solid;
        }

        [ZAction("object.light", "Change a light", "Işığı değiştir", Waits = true,
            Sentence = "Change the light {target} over {seconds} seconds", SentenceTr = "{target} ışığını {seconds} saniyede değiştir",
            Help = "Changes the brightness, colour and reach of a light, or of every light inside the object. Leave a field empty to keep it as it is. Brightness 0 turns the light off.",
            HelpTr = "Bir ışığın ya da objenin içindeki bütün ışıkların parlaklığını, rengini ve menzilini değiştirir. Aynı kalsın istediğini boş bırak. Parlaklık 0 ışığı kapatır.",
            Keywords = "lamp brightness intensity lamba parlaklık")]
        public static ZWait ChangeLight(ZContext context,
            [ZParam("Object", "Obje", Default = "this")] ZObject target,
            [ZParam("Brightness", "Parlaklık", Optional = true, Min = 0)] float? brightness = null,
            [ZParam("Colour", "Renk", Optional = true)] Color? color = null,
            [ZParam("Reach (metres)", "Menzil (metre)", Optional = true, Min = 0)] float? range = null,
            [ZParam("Seconds", "Saniye", Min = 0)] float seconds = 0f,
            [ZParam("Wait until done", "Bitene kadar bekle")] bool wait = false)
        {
            if (target == null)
                return ZWait.None;
            LightSourceToy[] lights = Parts<LightSourceToy>(context, target, "has no light.", "içinde ışık yok.");
            if (lights.Length == 0)
                return ZWait.None;
            return Run(context, target, new LightMotion
            {
                Kind = "light", Seconds = Duration(seconds), Easing = "linear", Lights = lights,
                ToBrightness = brightness.HasValue ? Mathf.Clamp(brightness.Value, 0f, 10000f) : (float?)null,
                ToRange = range.HasValue ? Mathf.Clamp(range.Value, 0f, 10000f) : (float?)null,
                ToColor = color,
            }, wait);
        }

        [ZAction("object.flicker", "Make a light flicker", "Işık titresin", Waits = true,
            Sentence = "Make {target} flicker for {seconds} seconds", SentenceTr = "{target} ışığı {seconds} saniye titresin",
            Help = "The light flickers like a broken lamp and then returns to how it was. 0 seconds goes on until you stop it.",
            HelpTr = "Işık bozuk bir lamba gibi titrer, sonra eski haline döner. 0 saniye sen durdurana kadar sürer.",
            Keywords = "lamp broken blink lamba titreme bozuk")]
        public static ZWait Flicker(ZContext context,
            [ZParam("Object", "Obje", Default = "this")] ZObject target,
            [ZParam("Seconds", "Saniye", Min = 0)] float seconds = 3f,
            [ZParam("Wait until done", "Bitene kadar bekle")] bool wait = false)
        {
            if (target == null)
                return ZWait.None;
            LightSourceToy[] lights = Parts<LightSourceToy>(context, target, "has no light.", "içinde ışık yok.");
            if (lights.Length == 0)
                return ZWait.None;
            return Run(context, target, new FlickerMotion { Kind = "light", Lights = lights, Seconds = Duration(seconds) }, wait && seconds > 0f);
        }

        [ZAction("object.settext", "Change the text of an object", "Objenin yazısını değiştir",
            Sentence = "Write {text} on {target}", SentenceTr = "{target}: {text} yaz",
            Help = "Changes what a Text object shows. It also works on everything inside the object.",
            HelpTr = "Bir Yazı objesinin gösterdiğini değiştirir. Objenin içindekilerde de çalışır.",
            Keywords = "sign label display yazı tabela")]
        public static void SetText(ZContext context,
            [ZParam("Object", "Obje", Default = "this")] ZObject target,
            [ZParam("Text", "Yazı", Picker = "multiline")] string text)
        {
            if (target == null)
                return;
            foreach (TextToy toy in Parts<TextToy>(context, target, "has no text to change.", "içinde değiştirilecek bir yazı yok."))
                ZParked.SetText(toy, text ?? string.Empty);
        }

        [ZAction("object.playanimation", "Play an animation", "Animasyon oynat",
            Sentence = "Play the animation {animation} on {target}", SentenceTr = "{target} üzerinde {animation} animasyonunu oynat",
            Help = "Plays the animation state with this name from its beginning. The animator is found on the object or inside it. The name must be written exactly as in Unity.",
            HelpTr = "Bu adlı animasyonu baştan oynatır. Animatör objede ya da içinde aranır. Ad Unity'dekiyle tıpatıp aynı yazılmalı.",
            Keywords = "animator clip state animasyon oynat")]
        public static void PlayAnimation(ZContext context,
            [ZParam("Object", "Obje", Default = "this")] ZObject target,
            [ZParam("Animation", "Animasyon", Picker = "animation")] string animation,
            [ZParam("Speed", "Hız", Min = 0)] float speed = 1f)
        {
            Animator animator = FindAnimator(context, target, animation);
            if (animator == null)
                return;
            if (string.IsNullOrEmpty(animation))
            {
                context.Report(ZText.Pick("Choose which animation to play.", "Hangi animasyonun oynayacağını seç."));
                return;
            }

            if (!ZAMERT.AnimationDTO.AnimatorHasState(animator, animation))
            {
                context.Report(ZText.Pick(ZText.F("The animator of '{0}' has no animation called '{1}'. Check the spelling in Unity.", target.Name, animation),
                    ZText.FTr("'{0}' animatöründe '{1}' adında bir animasyon yok. Unity'deki yazımı kontrol et.", target.Name, animation)));
                return;
            }

            Prepare(animator);
            animator.speed = Mathf.Clamp(speed, 0f, 100f);
            animator.Play(animation, -1, 0f);
        }

        [ZAction("object.setanimator", "Set a value of an animator", "Animatör değeri ayarla",
            Sentence = "Set {name} of the animator of {target} to {value}", SentenceTr = "{target} animatöründe {name} değerini {value} yap",
            Help = "Changes a parameter of the animator on the object or inside it. A trigger needs no value; for a yes or no value, empty means yes.",
            HelpTr = "Objedeki ya da içindeki animatörün bir değerini değiştirir. Tetikleyiciye değer gerekmez; evet-hayır değerinde boş, evet demektir.",
            Keywords = "animator parameter bool trigger animatör parametre")]
        public static void SetAnimator(ZContext context,
            [ZParam("Object", "Obje", Default = "this")] ZObject target,
            [ZParam("Name", "Ad")] string name,
            [ZParam("Value", "Değer", Optional = true)] object value = null)
        {
            Animator animator = FindAnimator(context, target, null);
            if (animator == null || string.IsNullOrEmpty(name))
                return;

            AnimatorControllerParameter parameter = animator.parameters.FirstOrDefault(x => string.Equals(x.name, name, StringComparison.Ordinal));
            if (parameter == null)
            {
                context.Report(ZText.Pick(ZText.F("The animator of '{0}' has no value called '{1}'.", target.Name, name),
                    ZText.FTr("'{0}' animatöründe '{1}' adında bir değer yok.", target.Name, name)));
                return;
            }

            Prepare(animator);
            switch (parameter.type)
            {
                case AnimatorControllerParameterType.Float: animator.SetFloat(name, ZValues.ToSingle(value)); break;
                case AnimatorControllerParameterType.Int: animator.SetInteger(name, ZValues.ToInt(value)); break;
                case AnimatorControllerParameterType.Trigger: animator.SetTrigger(name); break;
                default: animator.SetBool(name, value == null || ZValues.ToBool(value)); break;
            }
        }

        private static void Prepare(Animator animator)
        {
            foreach (AdminToyBase toy in animator.GetComponentsInChildren<AdminToyBase>(true))
                ObjectMotion.Prepare(toy);
        }

        private static Animator FindAnimator(ZContext context, ZObject target, string state)
        {
            if (target == null)
                return null;

            Animator animator = target.GameObject.GetComponent<Animator>()
                ?? target.GameObject.GetComponentsInChildren<Animator>(true).FirstOrDefault(x => string.IsNullOrEmpty(state) || ZAMERT.AnimationDTO.AnimatorHasState(x, state))
                ?? target.GameObject.GetComponentInParent<Animator>();
            if (animator == null && target.SchematicObject != null)
            {
                Animator[] all = target.SchematicObject.GetComponentsInChildren<Animator>(true);
                animator = all.Length == 1 ? all[0] : all.FirstOrDefault(x => !string.IsNullOrEmpty(state) && ZAMERT.AnimationDTO.AnimatorHasState(x, state));
            }

            if (animator == null || animator.runtimeAnimatorController == null)
            {
                context.Report(ZText.Pick(ZText.F("'{0}' has no animator with animations. Add one to the object in Unity.", target.Name),
                    ZText.FTr("'{0}' içinde animasyonu olan bir animatör yok. Unity'de objeye bir tane ekle.", target.Name)));
                return null;
            }

            return animator;
        }

        [ZAction("object.remove", "Remove an object", "Objeyi sil",
            Sentence = "Remove {target}", SentenceTr = "{target}: sil",
            Help = "Removes the object and everything inside it. Players, rooms and doors of the facility cannot be removed this way.",
            HelpTr = "Objeyi ve içindeki her şeyi siler. Oyuncular, odalar ve tesisin kapıları bu şekilde silinemez.",
            Keywords = "delete destroy kaldır yok et")]
        public static void Remove(ZContext context, [ZParam("Object", "Obje", Default = "this")] ZObject target)
        {
            if (target == null)
                return;

            GameObject go = target.GameObject;
            if (ReferenceHub.TryGetHub(go, out ReferenceHub _) || go.GetComponentInParent<RoomIdentifier>() != null || go.GetComponentInParent<DoorVariant>() != null)
            {
                context.Report(ZText.Pick(ZText.F("'{0}' is part of the facility and cannot be removed.", target.Name),
                    ZText.FTr("'{0}' tesisin bir parçası, silinemez.", target.Name)));
                return;
            }

            ObjectMotion.StopWhere(target, x => true);
            if (go.TryGetComponent(out NetworkIdentity _))
                NetworkServer.Destroy(go);
            else
                UnityEngine.Object.Destroy(go);
        }

        [ZAction("object.copy", "Copy an object", "Objeyi kopyala",
            Sentence = "Copy {target} to {position}", SentenceTr = "{target}: {position} konumuna kopyala",
            Help = "Makes a copy of the object with everything inside it and gives it back, so you can store it. Shapes, lights and texts are copied, hidden ones stay hidden; doors, items and interactions are not. Empty position and rotation keep the original's.",
            HelpTr = "Objenin içindekilerle birlikte bir kopyasını yapar ve geri verir, böylece saklayabilirsin. Şekiller, ışıklar ve yazılar kopyalanır, gizli olanlar gizli kalır; kapılar, eşyalar ve etkileşimler kopyalanmaz. Konum ve açı boşsa aslınınki kullanılır.",
            Keywords = "duplicate clone spawn çoğalt kopya")]
        public static ZObject Copy(ZContext context,
            [ZParam("Object", "Obje", Default = "this")] ZObject target,
            [ZParam("Position", "Konum", Optional = true)] Vector3? position = null,
            [ZParam("Rotation", "Açı", Optional = true, Type = "vector")] object rotation = null)
        {
            if (target == null)
                return null;
            return ZSpawns.Copy(context, target, position.HasValue ? Safe(position.Value) : target.Position, rotation != null ? Rotation(rotation) : target.Transform.rotation);
        }

        [ZAction("object.repair", "Repair an object", "Objeyi onar",
            Sentence = "Repair {target} by {amount}", SentenceTr = "{target}: {amount} kadar onar",
            Help = "Gives health back to an object that can be hit, up to its full health. 0 repairs it completely, also when it was broken. An object that is not hit by anything has no health to repair.",
            HelpTr = "Vurulabilen bir objeye can geri verir, en çok tam canına kadar. 0 tamamen onarır, kırılmışsa da. Hiçbir şeyin vurmadığı objenin onarılacak canı yoktur.",
            Keywords = "heal fix restore health onar can yenile")]
        public static void Repair(
            [ZParam("Object", "Obje", Default = "this")] ZObject target,
            [ZParam("Health to give back", "Geri verilecek can", Min = 0)] float amount = 0f)
        {
            if (target != null)
                ObjectHits.Repair(target, amount);
        }

        [ZMember("How much health the object has left. 0 when it is broken. Only objects that can be hit have health.", "Objenin kalan canı. Kırılmışsa 0. Sadece vurulabilen objelerin canı vardır.", Name = "Durability", Setter = nameof(SetDurability))]
        public static float Durability(ZObject target) => target == null ? 0f : ObjectHits.Health(target);

        public static void SetDurability(ZObject target, float value)
        {
            if (target != null)
                ObjectHits.SetHealth(target, value);
        }
    }
}
