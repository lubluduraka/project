using MistAndEcho.Core;
using MistAndEcho.Evidence;
using MistAndEcho.Interaction;
using MistAndEcho.Narrative;
using MistAndEcho.Player;
using MistAndEcho.Puzzles;
using MistAndEcho.Shore;
using MistAndEcho.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MistAndEcho.Audio
{
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class AudioManager : MonoBehaviour
    {
        private static AudioManager instance;
        internal static AudioBank Bank => instance ? instance.bank : null;
        private AudioBank bank;
        private AudioSource piano, effects, ending;
        private AmbientZonePlayer ambience;
        private FootstepController player;
        private MemoryFovPulse pulse;
        private NoteReaderUI note;
        private DialogueManager dialogue;
        private DialogueVoice voice;
        private EvidenceViewerUI viewer;
        private CipherBoxUI box;
        private EvidenceItemSO selection;
        private int line = -1;
        private int lastCode = -1;
        private Ambience fallback;
        private double nextPhrase;
        private int previous = -1;
        private int phrasesUntilTheme;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            if (instance) return;
            instance = new GameObject(nameof(AudioManager)).AddComponent<AudioManager>();
            DontDestroyOnLoad(instance.gameObject);
            SceneManager.sceneLoaded += instance.Bind;
        }

        private void Awake()
        {
            bank = Resources.Load<AudioBank>("MistAndEchoAudio");
            effects = gameObject.AddComponent<AudioSource>();
            effects.playOnAwake = false;
            effects.outputAudioMixerGroup = bank.sfx;
            voice = new DialogueVoice(gameObject.AddComponent<AudioSource>(), bank);
            piano = gameObject.AddComponent<AudioSource>();
            piano.playOnAwake = false;
            piano.outputAudioMixerGroup = bank.music;
            ambience = gameObject.AddComponent<AmbientZonePlayer>();
        }

        private void Start()
        {
            SettingsManager.RegisterAudioMixer(bank.music.audioMixer);
            ambience.Initialize(bank);
            nextPhrase = AudioSettings.dspTime + 1.5;
        }

        private void OnDestroy()
        {
            if (instance != this) return;
            SceneManager.sceneLoaded -= Bind;
            instance = null;
        }

        private void Bind(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == SceneLoader.Shore) ambience.BindCampfire(bank);
            if (mode != LoadSceneMode.Single) return;
            fallback = scene.name is SceneLoader.Shore or SceneLoader.Tower or "MainMenu"
                ? Ambience.Surf : Ambience.Field;
            line = -1;
            selection = null;
            lastCode = -1;
            player = FindAnyObjectByType<FootstepController>();
            note = FindAnyObjectByType<NoteReaderUI>(FindObjectsInactive.Include);
            if (note)
            {
                note.NoteOpened += OnRead;
                note.NoteClosed += OnFold;
            }
            dialogue = FindAnyObjectByType<DialogueManager>();
            viewer = FindAnyObjectByType<EvidenceViewerUI>(FindObjectsInactive.Include);
            box = FindAnyObjectByType<CipherBoxUI>(FindObjectsInactive.Include);
            var sensor = FindAnyObjectByType<InteractionSensor>();
            if (sensor) sensor.Interacted += OnInteract;
            var camera = FindAnyObjectByType<ThirdPersonCameraController>();
            pulse = camera ? camera.gameObject.AddComponent<MemoryFovPulse>() : null;

            var end = FindAnyObjectByType<EndingManager>();
            ending = end ? end.piano : null;
            if (ending)
            {
                ending.outputAudioMixerGroup = bank.music;
                end.burn.onClick.AddListener(OnLighter);
            }

            foreach (var button in FindObjectsByType<Button>(FindObjectsInactive.Include))
            {
                if (button.GetComponentInParent<MainMenuUI>(true) ||
                    button.GetComponentInParent<PauseMenuController>(true) ||
                    button.GetComponentInParent<SettingsMenuUI>(true))
                    button.onClick.AddListener(Click);
            }
        }

        private void LateUpdate()
        {
            if (SettingsManager.ActiveAudioMixer != bank.music.audioMixer)
                SettingsManager.RegisterAudioMixer(bank.music.audioMixer);

            bool paused = Time.timeScale == 0;
            // A transient whisper already has its own cue (e.g. a flash or a locked door).
            bool talking = dialogue && dialogue.IsDialogueActive && dialogue.CurrentSequence;
            var zone = player && player.CurrentZone != Ambience.Automatic ? player.CurrentZone : fallback;
            bool reading = talking || (note && note.IsOpen);
            ambience.Blend(zone, paused || reading);
            float musicGain = paused ? 0f : reading ? .22f : .44f;
            piano.volume = Mathf.MoveTowards(piano.volume, musicGain, Time.unscaledDeltaTime);
            if (ending && ending.isPlaying)
            {
                // EndingManager sets linear music gain on Play. The mixer now supplies it.
                ending.volume = 1;
                if (piano.isPlaying) piano.Stop();
                nextPhrase = AudioSettings.dspTime + 5;
            }
            else if (!paused && !reading && !piano.isPlaying && AudioSettings.dspTime >= nextPhrase)
            {
                if (bank.mistTheme && phrasesUntilTheme == 0)
                {
                    piano.clip = bank.mistTheme;
                    phrasesUntilTheme = 2;
                }
                else
                {
                    int index = Random.Range(0, bank.phrases.Length);
                    if (index == previous) index = (index + 1) % bank.phrases.Length;
                    piano.clip = bank.phrases[index];
                    previous = index;
                    if (phrasesUntilTheme > 0) phrasesUntilTheme--;
                }
                piano.Play();
                nextPhrase = AudioSettings.dspTime + piano.clip.length + Random.Range(4f, 8f);
            }

            int current = talking ? dialogue.CurrentLineIndex : -1;
            if (current >= 0 && current != line) Play(bank.click, .35f);
            line = current;
            voice.Update(talking && !paused ? dialogue : null);

            var item = viewer && viewer.panel && viewer.IsOpen ? viewer.Selected : null;
            if (item && item != selection)
            {
                if (item.itemId == "ColdLighter") OnLighter();
                else Play(bank.paper, .42f);
            }
            selection = item;

            // Turn can come from a button, keyboard, gamepad or scroll wheel.
            if (box && box.panel && box.IsOpen)
            {
                // CipherBoxUI.Code allocates a string on every read.
                int digits = 0;
                foreach (var dial in box.dials)
                    if (dial.gameObject.activeSelf)
                        digits = digits * 10 + (dial.digit.text[0] - '0');
                if (lastCode >= 0 && digits != lastCode) Play(bank.dial, .45f);
                lastCode = digits;
            }
            else lastCode = -1;
        }

        private void OnInteract(IInteractable target, Transform _)
        {
            switch (target)
            {
                case KeyLockInteractable or ReadableNoteInteractable or DialogueInteractable: break;
                case ShoreGateDemo gate: Play(gate.HasKey ? bank.unlock : bank.locked); break;
                case CipherBoxPuzzle: Play(bank.dial, .35f); break;
                default: Click(); break;
            }
        }

        private void Click() => Play(bank.click);
        private void OnRead(NoteData _) => Play(bank.paper);
        private void OnFold() => Play(bank.fold);
        private void OnLighter() => Play(bank.lighter);
        private void Play(AudioClip clip, float gain = .65f) => effects.PlayOneShot(clip, gain);

        internal static void PuzzleCue(float frequency, bool echo)
        {
            if (!instance) return;
            if (echo)
            {
                instance.Play(Bank.memory);
                if (instance.pulse) instance.pulse.Trigger();
                return;
            }
            // TASK-08 identifies its placeholder cues by frequency.
            instance.Play(frequency switch
            {
                137 => Bank.locked,
                235 => Bank.dial,
                _ => Bank.unlock
            });
        }
    }
}
