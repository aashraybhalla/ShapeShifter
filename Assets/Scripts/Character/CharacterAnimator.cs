using System;
using DG.Tweening;
using Helper;
using UnityEngine;

namespace Character
{
    public class CharacterAnimator : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _spriteRenderer;
        [Header("Eyes Settings")]
        public Transform eyes;
        public float targetScale = 0.3f;
        public float scaleDuration = 0.5f;

        [Header("Sprites")]
        [SerializeField]
        private Sprite circleSprite;
        [SerializeField]
        private Sprite squareSprite;
        [SerializeField]
        private Sprite triangleSprite;
        [SerializeField]
        private Color circleColor;
        [SerializeField]
        private Color squareColor;
        [SerializeField]
        private Color triangleColor;

        [Header("Particles")][SerializeField] private ParticleSystem _jumpParticles;
        [SerializeField] private ParticleSystem _launchParticles;
        [SerializeField] private ParticleSystem _moveParticles;
        [SerializeField] private ParticleSystem _landParticles;
        [SerializeField] private TrailRenderer trailRenderer;
        [Header("Audio Clips")]
        [SerializeField]
        private AudioClip[] _footsteps;

        private IInputController _player;
        private AudioSource _source;
        private Vector3 originalScale;
        private ShapeType currentShape;

        private CustomLogger logger;
        private void Awake()
        {
            References.InitializeCustomLogger(ref logger);
            _source = GetComponent<AudioSource>();
            _player = GetComponentInParent<IInputController>();
            if (_player == null)
            {
                logger.Error(LogCategories.Gameplay, "PlayerController not found in parent in character animator");
            }
            originalScale = transform.localScale;
        }
        private void Update()
        {
            if (_player == null) return;
            if (_player.FrameInput.x == 0f)
            {
                eyes.position = new Vector3(transform.position.x - 0.12f, transform.position.y - 0.03f, transform.position.z);
            }
            else if (_player.FrameInput.x < 0f)
            {

                eyes.position = new Vector3(transform.position.x - 0.36f, transform.position.y - 0.03f, transform.position.z);
            }

            else
            {
                eyes.position = new Vector3(transform.position.x + 0.12f, transform.position.y - 0.03f, transform.position.z);
            }
        }
        private void OnEnable()
        {
            _player.ShapeChanged += OnShapeChanged;
            _player.Jumped += OnJumped;
            _player.GroundedChanged += OnGroundedChanged;
        }
        private void OnDestroy()
        {
            DOTween.Kill(eyes);
            transform.DOKill();
        }

        private void OnDisable()
        {
            _player.ShapeChanged -= OnShapeChanged;
            _player.Jumped -= OnJumped;
            _player.GroundedChanged -= OnGroundedChanged;

        }
        public void OnShapeChanged(ShapeType currentShape)
        {
            Color tempColor = Color.white;
            this.currentShape = currentShape;
            if (_spriteRenderer == null) return;
            switch (currentShape)
            {
                case ShapeType.Circle:
                    _spriteRenderer.sprite = circleSprite;
                    tempColor = new Color(circleColor.r, circleColor.g, circleColor.b, 255);

                    break;
                case ShapeType.Square:
                    _spriteRenderer.sprite = squareSprite;
                    tempColor = new Color(squareColor.r, squareColor.g, squareColor.b, 255);
                    break;
                case ShapeType.Triangle:
                    _spriteRenderer.sprite = triangleSprite;
                    tempColor = new Color(triangleColor.r, triangleColor.g, triangleColor.b, 255);
                    break;
            }
            _spriteRenderer.color = tempColor;
            if (trailRenderer != null)
                trailRenderer.startColor = tempColor;

        }

        // Start is called before the first frame update
        void Start()
        {
            eyes.DOScaleY(targetScale, scaleDuration).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo);

        }
        private void OnJumped()
        {
            switch (currentShape)
            {
                case ShapeType.Circle:
                    GameUtilities.ApplyStretchAndSquash(transform, originalScale, 0.6f, 0.2f);
                    break;
                case ShapeType.Square:
                    GameUtilities.ApplyStretchAndSquash(transform, originalScale, 0.8f, 0.2f);
                    break;
                case ShapeType.Triangle:
                    break;
            }
        }

        private void OnGroundedChanged(bool grounded, float impact)
        {
            if (grounded)
            {
                switch (currentShape)
                {
                    case ShapeType.Circle:
                        // Utilities.ApplyStretchAndSquash(transform, originalScale, 1.2f, 0.8f, 0.2f);
                        break;
                    case ShapeType.Square:
                        break;
                    case ShapeType.Triangle:
                        break;
                }
            }
        }
#if UNITY_EDITOR
        private void OnValidate()
        {
            References.InitializeCustomLogger(ref logger);
        }
        
#endif
    }
}
