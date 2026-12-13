using System.Collections.Generic;
using LabApi.Features.Wrappers;
using UnityEngine;

namespace ZamertNext.Library
{
    [ZLibrary(ZCategories.Effects)]
    public static class EffectActions
    {
        [ZAction("effect.give", "Give a status effect", "Etki ver",
            Sentence = "Give {players} the effect {effect} with strength {intensity} for {seconds} seconds",
            SentenceTr = "{players}: {effect} etkisini {intensity} güçle {seconds} saniye ver",
            Help = "The strength goes from 1 to 255; what it means depends on the effect. 0 seconds keeps the effect until the player dies. Giving the effect again replaces the old one.",
            HelpTr = "Güç 1 ile 255 arasındadır; ne işe yaradığı etkiye göre değişir. 0 saniye, oyuncu ölene kadar sürer. Etkiyi tekrar vermek eskisinin yerini alır.",
            Keywords = "buff debuff status poison speed slow effect etki zehir hız")]
        public static void Give(
            ZContext context,
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Effect", "Etki", Picker = "list:effects")] string effect,
            [ZParam("Strength", "Güç", Min = 1, Max = 255)] int intensity = 1,
            [ZParam("Seconds", "Saniye", Min = 0)] float seconds = 0f)
        {
            if (!ZPlayerTools.TryEffectType(effect, out _))
            {
                context.Report(ZText.Pick(ZText.F("There is no effect called '{0}'.", effect), ZText.FTr("'{0}' adında bir etki yok.", effect)));
                return;
            }

            byte strength = (byte)Mathf.Clamp(intensity, 1, 255);
            foreach (Player player in ZPlayerTools.Living(players))
                ZPlayerTools.FindEffect(player, effect)?.ServerSetState(strength, Mathf.Clamp(seconds, 0f, 1000000f));
        }

        [ZAction("effect.remove", "Take a status effect away", "Bir etkiyi kaldır",
            Sentence = "Take the effect {effect} from {players}", SentenceTr = "{players}: {effect} etkisini kaldır",
            Keywords = "cure clear remove etki temizle")]
        public static void Remove(
            ZContext context,
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Effect", "Etki", Picker = "list:effects")] string effect)
        {
            if (!ZPlayerTools.TryEffectType(effect, out _))
            {
                context.Report(ZText.Pick(ZText.F("There is no effect called '{0}'.", effect), ZText.FTr("'{0}' adında bir etki yok.", effect)));
                return;
            }

            foreach (Player player in ZPlayerTools.Copy(players))
                ZPlayerTools.FindEffect(player, effect)?.ServerDisable();
        }

        [ZAction("effect.removeall", "Take all status effects away", "Bütün etkileri kaldır",
            Sentence = "Take all effects from {players}", SentenceTr = "{players}: bütün etkileri kaldır",
            Help = "Good and bad effects both go. This also ends freezing, invisibility and speed changes.",
            HelpTr = "İyi ve kötü bütün etkiler gider. Dondurma, görünmezlik ve hız değişikliği de biter.",
            Keywords = "cure clear reset etki temizle")]
        public static void RemoveAll([ZParam("Players", "Oyuncular", Default = "player")] List<Player> players)
        {
            foreach (Player player in ZPlayerTools.Copy(players))
                player.DisableAllEffects();
        }
    }
}
