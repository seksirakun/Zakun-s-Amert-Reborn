using System.Collections.Generic;
using System.Linq;
using LabApi.Features.Wrappers;
using MapGeneration.Spawnables;
using PlayerRoles.Voice.LandlinePhones;
using UnityEngine;
using ZamertNext.Features;

namespace ZamertNext.Library
{
    [ZLibrary(ZCategories.Phone)]
    public static class PhoneActions
    {
        [ZAction("phone.ring", "Make a phone ring", "Telefonu çaldır",
            Sentence = "Make {phone} ring", SentenceTr = "{phone} telefonunu çaldır",
            Help = "The phone rings like a real call. Whoever presses the key on it answers. It stops by itself after a while.",
            HelpTr = "Telefon gerçek bir arama gibi çalar. Üstünde tuşa basan açar. Bir süre sonra kendiliğinden susar.",
            Keywords = "phone landline call ring telefon ara çal")]
        public static void Ring([ZParam("Phone", "Telefon")] ZPhone phone)
        {
            if (Ready(phone) && phone.State != LandlinePhone.PhoneState.InCall)
                phone.SetState(LandlinePhone.PhoneState.Ringing);
        }

        [ZAction("phone.connect", "Pick up a phone", "Telefonu aç",
            Sentence = "Connect {phone} to the call", SentenceTr = "{phone} telefonunu görüşmeye bağla",
            Help = "Everybody close to a connected phone hears those at the other connected phones. The game hangs up after a while of silence, unless you give the seconds to stay open.",
            HelpTr = "Bağlı bir telefonun yanındaki herkes öteki bağlı telefonların yanındakileri duyar. Açık kalma süresi vermezsen oyun bir süre sessizlikten sonra kapatır.",
            Keywords = "phone landline call answer connect telefon bağla aç görüşme")]
        public static void Connect(
            [ZParam("Phone", "Telefon")] ZPhone phone,
            [ZParam("Seconds to stay open", "Açık kalma süresi", Min = 0, Help = "0 leaves it to the game.", HelpTr = "0 oyuna bırakır.")] float seconds = 0f)
        {
            if (!Ready(phone))
                return;
            phone.SetState(LandlinePhone.PhoneState.InCall);
            phone.Base.ServerConfirmUsage();
            Phones.Instance?.KeepOpen(phone, seconds);
        }

        [ZAction("phone.hangup", "Hang up a phone", "Telefonu kapat",
            Sentence = "Hang up {phone}", SentenceTr = "{phone} telefonunu kapat",
            Help = "Ends the ringing or the call of this phone. When only one other phone is left in the call, the game hangs that one up too.",
            HelpTr = "Bu telefonun çalmasını ya da görüşmesini bitirir. Görüşmede tek bir telefon kalırsa oyun onu da kapatır.",
            Keywords = "phone landline call end stop telefon kapat bitir")]
        public static void HangUp([ZParam("Phone", "Telefon")] ZPhone phone)
        {
            if (Ready(phone) && phone.State != LandlinePhone.PhoneState.Idle)
                phone.SetState(phone.State == LandlinePhone.PhoneState.InCall ? LandlinePhone.PhoneState.Disconnected : LandlinePhone.PhoneState.Idle);
        }

        [ZAction("audiolog.play", "Play a recording", "Ses kaydı çal",
            Sentence = "Play the recording nearest to {position}", SentenceTr = "{position} konumuna en yakın ses kaydını çal",
            Help = "Starts the audio log of the facility that is closest to the place. Nothing happens while it is already playing. The result tells if it was started.",
            HelpTr = "Tesisteki ses kayıtlarından yere en yakın olanı başlatır. Zaten çalıyorsa bir şey olmaz. Sonuç kaydın başlayıp başlamadığını söyler.",
            Keywords = "audio log tape recording kayıt kaset çal")]
        public static bool PlayLog([ZParam("Near", "Yakın", Default = "player")] Vector3 position)
        {
            AudioLog log = AudioLog.Instances.Where(x => x != null).OrderBy(x => (x.transform.position - position).sqrMagnitude).FirstOrDefault();
            if (log == null || log.IsPlaying)
                return false;
            log.ServerInteract(null, 0);
            return log.IsPlaying;
        }

        private static bool Ready(ZPhone phone) => phone != null && phone.Exists;

        [ZGlobal("allPhones", "Every landline phone of the facility.", "Tesisteki bütün sabit telefonlar.")]
        public static List<ZPhone> AllPhones() => LandlinePhone.AllInstances.Where(x => x != null).Select(ZPhone.Of).ToList();

        [ZFunction("The landline phone closest to a place, or nothing.", "Bir yere en yakın sabit telefon ya da boş.")]
        public static ZPhone NearestPhone(Vector3 position)
        {
            return ZPhone.Of(LandlinePhone.AllInstances.Where(x => x != null).OrderBy(x => (x.transform.position - position).sqrMagnitude).FirstOrDefault());
        }

        [ZFunction("The landline phone with this name, or nothing.", "Bu ada sahip sabit telefon ya da boş.")]
        public static ZPhone FindPhone(string name)
        {
            string wanted = (name ?? string.Empty).Trim();
            return ZPhone.Of(LandlinePhone.AllInstances.FirstOrDefault(x => x != null && ZNames.Same(x.PhoneName, wanted)));
        }
    }
}
