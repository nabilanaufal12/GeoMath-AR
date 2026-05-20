// =============================================================
//  FILE: ShapeController.cs
//  PATH: Assets/Scripts/Core/ShapeController.cs
//  DESC: Mengelola interaksi input (Tap/Raycast) pada placeholder
//        3D Balok, mengelola state objek, animasi idle, dan
//        feedback visual saat dipilih.
//        Skrip ini TIDAK tahu apa-apa tentang UI — ia hanya
//        memberi tahu UIManager ketika state berubah.
// =============================================================

using UnityEngine;
using DG.Tweening;

public class ShapeController : MonoBehaviour
{
    // ─── State Machine ────────────────────────────────────────
    private enum ShapeState
    {
        Idle,       // Belum dipilih, animasi idle berjalan
        Selected,   // Objek dipilih, UI info tampil
        Unfolded    // Jaring-jaring dibuka (dipakai di fase berikutnya)
    }

    // ─── Inspector ───────────────────────────────────────────

    [Header("── Data ─────────────────────────────────────────")]
    [SerializeField] private ShapeData shapeData;

    [Header("── Visual (Greybox) ─────────────────────────────")]
    [Tooltip("Material saat objek tidak dipilih")]
    [SerializeField] private Material matNormal;
    [Tooltip("Material saat objek dipilih (warna terang/highlight)")]
    [SerializeField] private Material matSelected;

    [Header("── Input ────────────────────────────────────────")]
    [Tooltip("Layer yang dipakai oleh objek interaktif (buat layer 'Interactable' di Unity)")]
    [SerializeField] private LayerMask interactableLayer;
    [Tooltip("Biarkan kosong — akan otomatis ambil Camera.main")]
    [SerializeField] private Camera    mainCamera;

    [Header("── Animasi Idle ──────────────────────────────────")]
    [SerializeField] private float rotationSpeed   = 22f;
    [SerializeField] private bool  enableFloat     = true;
    [SerializeField] private float floatAmplitude  = 0.12f;
    [SerializeField] private float floatDuration   = 1.4f; // detik per setengah siklus

    [Header("── Animasi Tap Feedback ──────────────────────────")]
    [SerializeField] private float tapScaleUp      = 1.18f;
    [SerializeField] private float tapScaleDuration = 0.14f;

    // ─── Private State ────────────────────────────────────────
    private ShapeState  _state = ShapeState.Idle;
    private Renderer    _renderer;
    private Vector3     _originalPosition;
    private Vector3     _originalScale;
    private Tween       _floatTween;
    private bool        _inputEnabled = true;

    // ─── Lifecycle ────────────────────────────────────────────

    private void Awake()
    {
        _renderer        = GetComponent<Renderer>();
        _originalPosition = transform.position;
        _originalScale    = transform.localScale;

        if (mainCamera == null)
            mainCamera = Camera.main;

        if (shapeData == null)
            Debug.LogWarning($"[ShapeController] ShapeData belum di-assign pada {gameObject.name}!");
    }

    private void Start()
    {
        ApplyMaterial(matNormal);
        StartIdleFloat();
    }

    private void Update()
    {
        if (!_inputEnabled) return;

        HandleIdleRotation();
        HandleInput();
    }

    private void OnDestroy()
    {
        DOTween.Kill(transform);
        _floatTween?.Kill();
    }

    // ─── Input Handling ──────────────────────────────────────

    /// <summary>
    /// Mendukung klik mouse (Unity Editor / testing) DAN sentuhan layar (Android).
    /// </summary>
    private void HandleInput()
    {
        bool   tapped = false;
        Ray    ray    = default;

        // --- Mouse input (Editor & standalone) ---
        if (Input.GetMouseButtonDown(0))
        {
            ray   = mainCamera.ScreenPointToRay(Input.mousePosition);
            tapped = true;
        }
        // --- Touch input (Android device) ---
        else if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
        {
            ray   = mainCamera.ScreenPointToRay(Input.GetTouch(0).position);
            tapped = true;
        }

        if (!tapped) return;

        // Raycast ke layer interaktif saja (lebih efisien)
        if (Physics.Raycast(ray, out RaycastHit hit, 150f, interactableLayer))
        {
            // Hanya proses jika yang kena adalah objek ini sendiri
            if (hit.collider.gameObject == gameObject)
            {
                OnTapped();
            }
            else
            {
                // User tap objek interaktif lain → deselect objek ini
                if (_state == ShapeState.Selected)
                    TransitionToIdle();
            }
        }
        else
        {
            // Tap di area kosong → deselect
            if (_state == ShapeState.Selected)
                TransitionToIdle();
        }
    }

    // ─── State Transitions ───────────────────────────────────

    private void OnTapped()
    {
        if (_state == ShapeState.Selected) return; // sudah terpilih, abaikan

        TransitionToSelected();
    }

    private void TransitionToSelected()
    {
        _state = ShapeState.Selected;

        // 1. Feedback skala (bounce: besar → normal)
        transform.DOKill();
        transform.DOScale(_originalScale * tapScaleUp, tapScaleDuration)
            .SetEase(Ease.OutQuad)
            .OnComplete(() =>
            {
                transform.DOScale(_originalScale, tapScaleDuration * 1.5f)
                    .SetEase(Ease.OutBack);
            })
            .SetLink(gameObject);

        // 2. Ganti material ke highlighted
        ApplyMaterial(matSelected);

        // 3. Hentikan animasi float agar objek "diam" saat dipilih
        StopIdleFloat();

        // 4. Beritahu UIManager
        if (UIManager.Instance != null)
            UIManager.Instance.LoadShapeData(shapeData);
        else
            Debug.LogWarning("[ShapeController] UIManager.Instance tidak ditemukan di scene!");
    }

    private void TransitionToIdle()
    {
        _state = ShapeState.Idle;

        // 1. Kembalikan material normal
        ApplyMaterial(matNormal);

        // 2. Kembalikan skala ke normal (jika ada perubahan)
        transform.DOScale(_originalScale, 0.2f)
            .SetEase(Ease.OutBack)
            .SetLink(gameObject);

        // 3. Kembali ke posisi awal, lalu mulai float lagi
        transform.DOMove(_originalPosition, 0.3f)
            .SetEase(Ease.OutCubic)
            .OnComplete(StartIdleFloat)
            .SetLink(gameObject);

        // 4. Beritahu UIManager untuk reset
        if (UIManager.Instance != null)
            UIManager.Instance.ResetUI();
    }

    // ─── Idle Animations ─────────────────────────────────────

    private void HandleIdleRotation()
    {
        // Hanya rotasi saat Idle, agar tidak "kabur" saat dipilih
        if (_state == ShapeState.Idle)
        {
            transform.Rotate(Vector3.up, rotationSpeed * Time.deltaTime, Space.World);
        }
    }

    private void StartIdleFloat()
    {
        if (!enableFloat) return;

        _floatTween?.Kill();

        // Gerak naik-turun smooth seperti melayang di udara
        _floatTween = transform
            .DOMoveY(_originalPosition.y + floatAmplitude, floatDuration)
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo)
            .SetLink(gameObject);
    }

    private void StopIdleFloat()
    {
        _floatTween?.Kill();
        _floatTween = null;
    }

    // ─── Utilities ───────────────────────────────────────────

    private void ApplyMaterial(Material mat)
    {
        if (mat != null)
            _renderer.material = mat;
    }

    /// <summary>
    /// Aktifkan/nonaktifkan semua input dari luar (misal: saat cutscene / intro).
    /// </summary>
    public void SetInputEnabled(bool enabled)
    {
        _inputEnabled = enabled;
    }

    /// <summary>
    /// Getter state untuk skrip lain (misal: AnimationController nanti).
    /// </summary>
    public bool IsSelected => _state == ShapeState.Selected;
}