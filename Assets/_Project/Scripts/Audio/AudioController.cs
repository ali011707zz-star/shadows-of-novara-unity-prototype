using UnityEngine;

namespace Novara.Audio
{
    public sealed class AudioController : MonoBehaviour
    {
        [SerializeField] private AudioClip engineStartClip;
        [SerializeField] private AudioClip[] engineLoopClips;
        [SerializeField] private AudioClip tireSquealClip;
        [SerializeField] private AudioClip[] footstepClips;

        private AudioSource _engineSrc;
        private AudioSource _squealSrc;
        private AudioSource _sfxSrc;
        private float _stepCooldown;

        private void Awake()
        {
            EnsureSources();
        }

        private void EnsureSources()
        {
            if (_engineSrc == null)
            {
                _engineSrc = gameObject.AddComponent<AudioSource>();
                _engineSrc.loop = true;
                _engineSrc.playOnAwake = false;
                _engineSrc.spatialBlend = 0.25f;
                _engineSrc.volume = 0.28f;
            }
            if (_squealSrc == null)
            {
                _squealSrc = gameObject.AddComponent<AudioSource>();
                _squealSrc.loop = true;
                _squealSrc.playOnAwake = false;
                _squealSrc.volume = 0f;
            }
            if (_sfxSrc == null)
            {
                _sfxSrc = gameObject.AddComponent<AudioSource>();
                _sfxSrc.playOnAwake = false;
                _sfxSrc.volume = 0.35f;
            }
        }

        public void SetClips(AudioClip start, AudioClip[] loops, AudioClip squeal, AudioClip[] steps)
        {
            engineStartClip = start;
            engineLoopClips = loops;
            tireSquealClip = squeal;
            footstepClips = steps;
        }

        public void PlayEngineStart()
        {
            EnsureSources();
            if (engineStartClip != null) _sfxSrc.PlayOneShot(engineStartClip, 0.4f);
            if (engineLoopClips != null && engineLoopClips.Length > 0 && engineLoopClips[0] != null)
            {
                _engineSrc.clip = engineLoopClips[0];
                _engineSrc.Play();
            }
        }

        public void StopEngine()
        {
            EnsureSources();
            if (_engineSrc.isPlaying) _engineSrc.Stop();
            if (_squealSrc.isPlaying) _squealSrc.Stop();
        }

        public void UpdateEngine(float pitch, float throttleAbs, bool squealing)
        {
            EnsureSources();
            if (!_engineSrc.isPlaying) return;
            _engineSrc.pitch = Mathf.Clamp(pitch, 0.65f, 2.0f);
            _engineSrc.volume = Mathf.Lerp(0.18f, 0.42f, throttleAbs);

            if (squealing && tireSquealClip != null)
            {
                if (_squealSrc.clip != tireSquealClip) _squealSrc.clip = tireSquealClip;
                if (!_squealSrc.isPlaying) _squealSrc.Play();
                _squealSrc.volume = Mathf.MoveTowards(_squealSrc.volume, 0.24f, Time.deltaTime * 4f);
            }
            else if (_squealSrc.isPlaying)
            {
                _squealSrc.volume = Mathf.MoveTowards(_squealSrc.volume, 0f, Time.deltaTime * 5f);
                if (_squealSrc.volume <= 0.01f) _squealSrc.Stop();
            }
        }

        public void TickFootsteps(float horizontalSpeed, bool isGrounded)
        {
            EnsureSources();
            if (!isGrounded || horizontalSpeed < 0.7f || footstepClips == null || footstepClips.Length == 0)
            {
                _stepCooldown = 0.08f;
                return;
            }
            _stepCooldown -= Time.deltaTime;
            if (_stepCooldown > 0f) return;

            float strideInterval = Mathf.Lerp(0.56f, 0.27f, Mathf.Clamp01((horizontalSpeed - 1.5f) / 6.5f));
            _stepCooldown = strideInterval;
            var clip = footstepClips[Random.Range(0, footstepClips.Length)];
            if (clip != null)
            {
                _sfxSrc.pitch = Random.Range(0.92f, 1.08f);
                _sfxSrc.PlayOneShot(clip, Mathf.Clamp01(horizontalSpeed / 6f) * 0.30f);
            }
        }
    }
}
