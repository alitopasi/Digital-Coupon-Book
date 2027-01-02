/* expo-audio exposes imperative AudioPlayer instances by design. Playback and
   volume changes happen in user callbacks after render. */
/* eslint-disable react-hooks/immutability */
import { setAudioModeAsync, useAudioPlayer } from 'expo-audio';
import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useRef,
  useState,
  type ReactNode,
} from 'react';

const PAGE_FLIP_SOUND = require('../assets/sounds/page-flip.mp3');
const PAGE_TEAR_SOUND = require('../assets/sounds/page-tear.mp3');

type SoundContextValue = {
  soundOn: boolean;
  toggleSound: () => void;
  playPageFlip: () => void;
  playPageTear: () => void;
};

const SoundContext = createContext<SoundContextValue | undefined>(undefined);

export function SoundProvider({ children }: { children: ReactNode }) {
  const player = useAudioPlayer(PAGE_FLIP_SOUND);
  const tearPlayer = useAudioPlayer(PAGE_TEAR_SOUND);
  const [soundOn, setSoundOn] = useState(true);
  const soundOnRef = useRef(true);

  const replayPageFlipNow = useCallback(() => {
    if (!soundOnRef.current) return;

    if (!player.isLoaded) {
      // The player reports unloaded after the first clip on this runtime.
      // Replacing the source on the same player resets it to the beginning.
      player.replace(PAGE_FLIP_SOUND);
      player.volume = 0.95;
      player.setPlaybackRate(0.95 + Math.random() * 0.12);
      player.play();
      return;
    }

    player.volume = 0.95;
    player.setPlaybackRate(0.95 + Math.random() * 0.12);
    player.pause();
    void player.seekTo(0).catch((error) => {
      console.warn('Could not rewind the page flip sound.', error);
    });
    player.play();
  }, [player]);

  const playPageFlip = useCallback(() => {
    if (!soundOnRef.current) return;
    replayPageFlipNow();
  }, [replayPageFlipNow]);

  const playPageTear = useCallback(() => {
    if (!soundOnRef.current) return;

    if (!tearPlayer.isLoaded) {
      tearPlayer.replace(PAGE_TEAR_SOUND);
      tearPlayer.volume = 0.95;
      tearPlayer.play();
      return;
    }

    tearPlayer.volume = 0.95;
    tearPlayer.pause();
    void tearPlayer.seekTo(0).catch((error) => {
      console.warn('Could not rewind the page tear sound.', error);
    });
    tearPlayer.play();
  }, [tearPlayer]);

  const toggleSound = useCallback(() => {
    const nextSoundState = !soundOnRef.current;
    soundOnRef.current = nextSoundState;
    setSoundOn(nextSoundState);
    player.muted = !nextSoundState;
    player.volume = nextSoundState ? 1 : 0;
    tearPlayer.muted = !nextSoundState;
    tearPlayer.volume = nextSoundState ? 1 : 0;

    if (!nextSoundState) {
      player.pause();
      tearPlayer.pause();
    }
  }, [player, tearPlayer]);

  useEffect(() => {
    void setAudioModeAsync({
      playsInSilentMode: true,
      interruptionMode: 'mixWithOthers',
    }).catch((error) => {
      console.warn('Could not configure page flip audio mode:', error);
    });

    const subscription = player.addListener('playbackStatusUpdate', (status) => {
      if (status.error) {
        console.warn('Page flip audio error:', status.error);
        return;
      }

    });
    const tearSubscription = tearPlayer.addListener('playbackStatusUpdate', (status) => {
      if (status.error) {
        console.warn('Page tear audio error:', status.error);
      }
    });

    return () => {
      subscription.remove();
      tearSubscription.remove();
      player.pause();
      tearPlayer.pause();
    };
  }, [player, tearPlayer, replayPageFlipNow]);

  const value = useMemo(
    () => ({ soundOn, toggleSound, playPageFlip, playPageTear }),
    [soundOn, toggleSound, playPageFlip, playPageTear],
  );

  return <SoundContext.Provider value={value}>{children}</SoundContext.Provider>;
}

export function useSound() {
  const context = useContext(SoundContext);
  if (!context) {
    throw new Error('useSound must be used inside SoundProvider');
  }
  return context;
}
