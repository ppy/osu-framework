// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Runtime.InteropServices;
using AVFoundation;
using Foundation;
using ManagedBass;
using ManagedBass.Fx;
using ManagedBass.Mix;
using osu.Framework.Extensions.ObjectExtensions;
using SDL;
using mysoundlib_cs;
using UIKit;
using static SDL.SDL3;

namespace osu.Framework.iOS
{
    /// <summary>
    /// Base <see cref="UIApplicationDelegate"/> implementation for osu!framework applications.
    /// </summary>
    public abstract class GameApplicationDelegate : UIResponder, IUIApplicationDelegate, IUISceneDelegate
    {
        private const string output_volume = "outputVolume";

        private static readonly OutputVolumeObserver output_volume_observer = new OutputVolumeObserver();

        public IOSGameHost Host { get; private set; } = null!;

        public virtual bool FinishedLaunching(UIApplication application, NSDictionary? launchOptions)
        {
            return true;
        }

        public void WillConnect(UIScene scene, UISceneSession session, UISceneConnectionOptions connectionOptions)
        {
            mapLibraryNames();

            SDL_SetMainReady();
            SDL_SetiOSEventPump(true);

            var audioSession = AVAudioSession.SharedInstance();

            // Set the default audio session to one that obeys the mute switch and does not mix with other audio,
            // and insert an observer to disregard the mute switch when the user presses volume up/down.
            audioSession.SetCategory(AVAudioSessionCategory.SoloAmbient);
            audioSession.AddObserver(output_volume_observer, output_volume, NSKeyValueObservingOptions.New, 0);

            // This method should never block. Luckily for us, `Host.Run` doesn't block for iOS hosts.
            Host = new IOSGameHost();
            Host.Run(CreateGame());
            if (connectionOptions.UrlContexts.IsNotNull())
                OpenUrlContexts(scene, connectionOptions.UrlContexts);
        }

        public void OpenUrlContexts(UIScene scene, NSSet<UIOpenUrlContext> urlContexts)
        {
            foreach (var context in urlContexts)
                Host.Window.TriggerDragDrop(context.Url.Path!);
        }

        public virtual bool OpenUrl(UIApplication app, NSUrl url, NSDictionary options)
        {
            // copied verbatim from SDL: https://github.com/libsdl-org/SDL/blob/d252a8fe126b998bd1b0f4e4cf52312cd11de378/src/video/uikit/SDL_uikitappdelegate.m#L508-L535
            // the hope is that the SDL app delegate class does not have such handling exist there, but Apple does not provide a corresponding notification to make that possible.
            NSUrl? fileUrl = url.FilePathUrl;
            Host.Window.TriggerDragDrop(fileUrl != null ? fileUrl.Path! : url.AbsoluteString!);
            return true;
        }

        public override void BuildMenu(IUIMenuBuilder builder)
        {
            base.BuildMenu(builder);

            // Remove useless menus on iPadOS. This makes it almost match macOS, displaying only "Window" and "Help".
            attemptRemove(UIMenuIdentifier.File.GetConstant());
            attemptRemove(UIMenuIdentifier.Edit.GetConstant());
            attemptRemove(UIMenuIdentifier.Format.GetConstant());
            attemptRemove(UIMenuIdentifier.View.GetConstant());

            void attemptRemove(NSString? name)
            {
                if (name == null)
                    return;

                builder.RemoveMenu(name);
            }
        }

        /// <summary>
        /// Creates the <see cref="Game"/> class to launch.
        /// </summary>
        protected abstract Game CreateGame();

        private static void mapLibraryNames()
        {
            NativeLibrary.SetDllImportResolver(typeof(Bass).Assembly, (_, assembly, path) => NativeLibrary.Load("@rpath/bass.framework/bass", assembly, path));
            NativeLibrary.SetDllImportResolver(typeof(BassFx).Assembly, (_, assembly, path) => NativeLibrary.Load("@rpath/bass_fx.framework/bass_fx", assembly, path));
            NativeLibrary.SetDllImportResolver(typeof(BassMix).Assembly, (_, assembly, path) => NativeLibrary.Load("@rpath/bassmix.framework/bassmix", assembly, path));
            NativeLibrary.SetDllImportResolver(typeof(SDL3).Assembly, (_, assembly, path) => NativeLibrary.Load("@rpath/SDL3.framework/SDL3", assembly, path));
            NativeLibrary.SetDllImportResolver(typeof(MySoundLibrary).Assembly, (_, assembly, path) => NativeLibrary.Load("@rpath/mysoundlib.framework/mysoundlib", assembly, path));
        }

        private class OutputVolumeObserver : NSObject
        {
            public override void ObserveValue(NSString keyPath, NSObject ofObject, NSDictionary change, nint context)
            {
                switch (keyPath)
                {
                    case output_volume:
                        AVAudioSession.SharedInstance().SetCategory(AVAudioSessionCategory.Playback);
                        break;
                }
            }
        }
    }
}
