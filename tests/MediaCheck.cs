using System;
using System.IO;
using System.Threading.Tasks;
using Windows.Media.Playback;
using Windows.Media.Core;
using Windows.Storage.Streams;

namespace Orbit {
internal class MediaCheck {
    static async Task<int> Main() {
        var reader=new Player();
        await reader.Refresh();
        if(reader.LastFailure is UnauthorizedAccessException) {
            Console.WriteLine("Skipped because Windows denied media session access. Orbit will use media keys.");return 2;
        }
        if(reader.Available) {Console.WriteLine("Skipped because a player is already active.");return 2;}
        using(var stream=new InMemoryRandomAccessStream())
        using(var player=new MediaPlayer()) {
            // Uncompressed silent PCM, 30 seconds. Never send commands to other sessions.
            using(var w=new BinaryWriter(stream.AsStreamForWrite(),System.Text.Encoding.ASCII,true)) {
                w.Write("RIFF".ToCharArray());w.Write(480036);w.Write("WAVEfmt ".ToCharArray());w.Write(16);
                w.Write((short)1);w.Write((short)1);w.Write(8000);w.Write(16000);w.Write((short)2);w.Write((short)16);
                w.Write("data".ToCharArray());w.Write(480000);w.Write(new byte[480000]);
            }
            stream.Seek(0);
            var item=new MediaPlaybackItem(MediaSource.CreateFromStream(stream,"audio/wav"));
            var info=item.GetDisplayProperties();
            info.Type=Windows.Media.MediaPlaybackType.Music;
            var name="Orbit test "+Guid.NewGuid();
            info.MusicProperties.Title=name;
            info.MusicProperties.Artist="Orbit";
            item.ApplyDisplayProperties(info);
            player.IsMuted=true;player.Source=item;player.Play();
            for(int i=0;i<12;i++) {
                await Task.Delay(350);await reader.Refresh();
                if(reader.Title==name && reader.Playing)break;
            }
            Console.WriteLine("Windows player state "+player.PlaybackSession.PlaybackState);
            if(reader.LastFailure!=null) Console.WriteLine(reader.LastFailure);
            Console.WriteLine("Enabled "+player.SystemMediaTransportControls.IsEnabled+", status "+player.SystemMediaTransportControls.PlaybackStatus);
            try { var sessions=await Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager.RequestAsync();Console.WriteLine("Sessions "+sessions.GetSessions().Count); }
            catch(Exception ex) {Console.WriteLine(ex);}
            Console.WriteLine("Session present "+reader.Available+", metadata match "+(reader.Title==name)+", playing "+reader.Playing+", duration "+reader.Duration);
            if(reader.Title!=name || !reader.Playing)return 3;
            bool seek=await reader.Command(0,.5);
            await Task.Delay(450);
            bool pause=await reader.Command(0);
            await Task.Delay(450);
            await reader.Refresh();
            Console.WriteLine("Seek "+seek+" at "+player.PlaybackSession.Position.TotalSeconds+", pause "+pause+", playing "+reader.Playing);
            return pause && !reader.Playing && seek && player.PlaybackSession.Position.TotalSeconds>=14 ? 0 : 4;
        }
    }
}
}
