using System.Collections.Generic;
using System.Linq;
using LabApi.Features.Wrappers;
using MER.Features.Objects;
using UnityEngine;
using ZamertNext.Features;

namespace ZamertNext.Library
{
    [ZLibrary(ZCategories.Map)]
    public static class TeleportActions
    {
        private const string IdHelp = "The id you gave the Teleport in Unity or on the map.";
        private const string IdHelpTr = "Unity'de ya da haritada Teleport'a verdiğin kimlik.";

        private static List<TeleportObject> Known(ZContext context, string id)
        {
            List<TeleportObject> found = Teleports.Find(context.Project, id);
            if (found.Count == 0)
                context.Report(ZText.Pick(ZText.F("There is no teleport with the id '{0}' on the map.", id), ZText.FTr("Haritada '{0}' kimlikli bir ışınlayıcı yok.", id)));
            return found;
        }

        [ZAction("teleport.switch", "Turn a map teleport on or off", "Harita ışınlayıcısını aç ya da kapat",
            Sentence = "Turn the teleport {id} {on}", SentenceTr = "{id} ışınlayıcısını {on} yap",
            Help = "A teleport that is off lets players walk through it. It is on again when this project stops.",
            HelpTr = "Kapalı ışınlayıcının içinden oyuncular yürüyüp geçer. Bu proje durunca yeniden açılır.",
            Keywords = "teleport portal enable disable lock ışınla aç kapat kilitle geçit")]
        public static void Switch(
            ZContext context,
            [ZParam("Teleport", "Işınlayıcı", Help = IdHelp, HelpTr = IdHelpTr)] string id,
            [ZParam("On", "Açık", Default = "true")] bool on)
        {
            foreach (TeleportObject teleport in Known(context, id))
                Teleports.Turn(context.Project, teleport, on);
        }

        [ZAction("teleport.aim", "Change where a map teleport leads", "Harita ışınlayıcısının hedefini değiştir",
            Sentence = "Make the teleport {id} lead to {target}", SentenceTr = "{id} ışınlayıcısını {target} ışınlayıcısına bağla",
            Help = "The old targets come back when this project stops.", HelpTr = "Bu proje durunca eski hedefler geri gelir.",
            Keywords = "teleport portal target link ışınla hedef bağla geçit")]
        public static void Aim(
            ZContext context,
            [ZParam("Teleport", "Işınlayıcı", Help = IdHelp, HelpTr = IdHelpTr)] string id,
            [ZParam("Target", "Hedef", Help = IdHelp, HelpTr = IdHelpTr)] string target)
        {
            if (string.IsNullOrWhiteSpace(target) || Known(context, target).Count == 0)
                return;
            foreach (TeleportObject teleport in Known(context, id))
                Teleports.Aim(context.Project, teleport, target);
        }

        [ZAction("teleport.send", "Send players to a map teleport", "Oyuncuları harita ışınlayıcısına yolla",
            Sentence = "Send {players} to the teleport {id}", SentenceTr = "{players}: {id} ışınlayıcısına yolla",
            Help = "Puts the players where they would come out. When several teleports share the id, each player gets a random one.",
            HelpTr = "Oyuncuları çıkacakları yere koyar. Aynı kimlikte birden çok ışınlayıcı varsa her oyuncu rastgele birine gider.",
            Keywords = "teleport portal move ışınla gönder geçit")]
        public static void Send(
            ZContext context,
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Teleport", "Işınlayıcı", Help = IdHelp, HelpTr = IdHelpTr)] string id)
        {
            List<TeleportObject> found = Known(context, id);
            if (found.Count == 0)
                return;
            foreach (Player player in players.Where(x => x != null && !x.IsDestroyed && x.IsAlive).ToList())
            {
                TeleportObject target = found[Random.Range(0, found.Count)];
                player.Position = target.transform.position;
                player.LookRotation = target.transform.eulerAngles;
            }
        }

        [ZFunction("Yes when the map teleport with this id exists and is turned on.", "Bu kimlikteki harita ışınlayıcısı varsa ve açıksa evet.")]
        public static bool TeleportOn(ZContext context, string id) => Teleports.Find(context.Project, id).Any(Teleports.IsOn);
    }
}
