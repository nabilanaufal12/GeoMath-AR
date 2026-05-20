// =============================================================
//  FILE: UIManager.cs
//  PATH: Assets/Scripts/UI/UIManager.cs
//  DESC: Mengelola SEMUA elemen UI — visibilitas panel,
//        konten teks, animasi DOTween, dan status indikator.
//        Skrip lain cukup panggil UIManager.Instance.MetodeNya()
// =============================================================

using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

public class UIManager : MonoBehaviour
{
    // ─── Singleton ────────────────────────────────────────────
    public static UIManager Instance { get; private set; }

    // ─── Inspector References ─────────────────────────────────

    [Header("── TOP NAV BAR ──────────────────────────────────")]
    [SerializeField] private RectTransform  panel_TopNav;
    [SerializeField] private TextMeshProUGUI txt_AppTitle;
    [SerializeField] private Button          btn_Reset;

    [Header("── STATUS INDICATOR (floating, top-right) ────────")]
    [SerializeField] private RectTransform   panel_StatusIndicator;
    [SerializeField] private Image           img_StatusDot;
    [SerializeField] private TextMeshProUGUI txt_StatusLabel;

    [Header("── SHAPE INFO PANEL (floating, bottom) ───────────")]
    [SerializeField] private RectTransform   panel_ShapeInfo;
    [SerializeField] private CanvasGroup     cg_ShapeInfo;
    [SerializeField] private TextMeshProUGUI txt_ShapeName;
    [SerializeField] private TextMeshProUGUI txt_ShapeDesc;
    [SerializeField] private TextMeshProUGUI txt_Sisi;
    [SerializeField] private TextMeshProUGUI txt_Rusuk;
    [SerializeField] private TextMeshProUGUI txt_TitikSudut;

    [Header("── FORMULA PANEL (floating, bottom) ───────────────")]
    [SerializeField] private RectTransform   panel_Formula;
    [SerializeField] private CanvasGroup     cg_Formula;
    [SerializeField] private TextMeshProUGUI txt_FormulaVolume;
    [SerializeField] private TextMeshProUGUI txt_FormulaLuas;
    [SerializeField] private TextMeshProUGUI txt_Step1;
    [SerializeField] private TextMeshProUGUI txt_Step2;
    [SerializeField] private TextMeshProUGUI txt_Step3;

    [Header("── ACTION BUTTONS (floating, bottom) ──────────────")]
    [SerializeField] private RectTransform   panel_ActionButtons;
    [SerializeField] private Button          btn_ShowInfo;
    [SerializeField] private Button          btn_ShowFormula;

    [Header("── ANIMASI ──────────────────────────────────────────")]
    [SerializeField] private float panelAnimDuration = 0.38f;
    [SerializeField] private Ease  panelShowEase     = Ease.OutBack;
    [SerializeField] private Ease  panelHideEase     = Ease.InBack;
    [SerializeField] private float stepDelay         = 0.6f; // jeda antar langkah rumus

    // ─── Private State ────────────────────────────────────────
    private bool   _isInfoVisible    = false;
    private bool   _isFormulaVisible = false;
    private Tween  _dotPulseTween;
    private Tween  _stepCoroutineTween;

    // Warna indikator status
    private static readonly Color ColorIdle   = new Color(0.90f, 0.30f, 0.30f, 1f); // merah
    private static readonly Color ColorActive = new Color(0.25f, 0.82f, 0.48f, 1f); // hijau

    // Offset posisi panel (panel disembunyikan ke bawah layar)
    private const float PANEL_HIDDEN_Y  = -350f;
    private const float PANEL_VISIBLE_Y =   20f;

    // ─── Lifecycle ────────────────────────────────────────────

    private void Awake()
    {
        // Singleton pattern yang aman
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        SetupButtonListeners();
        InitializeUIState();
        PlayEntranceAnimation();
    }

    private void OnDestroy()
    {
        // Bersihkan semua tween saat objek hancur — cegah memory leak
        DOTween.Kill(this);
        _dotPulseTween?.Kill();
        _stepCoroutineTween?.Kill();
    }

    // ─── Setup ───────────────────────────────────────────────

    private void SetupButtonListeners()
    {
        btn_ShowInfo.onClick.AddListener(ToggleInfoPanel);
        btn_ShowFormula.onClick.AddListener(ToggleFormulaPanel);
        btn_Reset.onClick.AddListener(ResetUI);
    }

    /// <summary>
    /// Sembunyikan semua panel ke posisi awal (bawah layar / luar viewport)
    /// sebelum animasi masuk diputar.
    /// </summary>
    private void InitializeUIState()
    {
        // Sembunyikan panel di bawah layar (tidak terlihat)
        SetPanelPositionImmediate(panel_ShapeInfo, PANEL_HIDDEN_Y);
        SetPanelPositionImmediate(panel_Formula,   PANEL_HIDDEN_Y);

        cg_ShapeInfo.alpha = 0f;
        cg_Formula.alpha   = 0f;

        // Sembunyikan nav bar di atas layar
        panel_TopNav.anchoredPosition = new Vector2(0f, 120f);

        // Sembunyikan action buttons di bawah layar
        panel_ActionButtons.anchoredPosition = new Vector2(0f, -180f);

        // Sembunyikan status indicator di kanan layar
        panel_StatusIndicator.anchoredPosition = new Vector2(250f, 0f);

        // Set status awal
        SetStatus(false, "Tap objek untuk mulai");
    }

    /// <summary>
    /// Animasi masuk bertahap saat aplikasi pertama dibuka (staggered entrance).
    /// </summary>
    private void PlayEntranceAnimation()
    {
        // 1. Nav bar turun dari atas
        panel_TopNav.DOAnchorPosY(0f, 0.5f)
            .SetEase(Ease.OutCubic)
            .SetDelay(0.2f)
            .SetLink(gameObject);

        // 2. Status indicator masuk dari kanan
        panel_StatusIndicator.DOAnchorPosX(-16f, 0.45f)
            .SetEase(Ease.OutBack)
            .SetDelay(0.45f)
            .SetLink(gameObject);

        // 3. Action buttons naik dari bawah
        panel_ActionButtons.DOAnchorPosY(24f, 0.5f)
            .SetEase(Ease.OutBack)
            .SetDelay(0.65f)
            .SetLink(gameObject);
    }

    // ─── Public API ──────────────────────────────────────────

    /// <summary>
    /// Isi semua teks UI dengan data dari ShapeData ScriptableObject.
    /// Dipanggil oleh ShapeController ketika objek di-tap.
    /// </summary>
    public void LoadShapeData(ShapeData data)
    {
        // Isi teks Info Panel
        txt_ShapeName.text = data.shapeName.ToUpper();
        txt_ShapeDesc.text = data.shapeDescription;

        // Gunakan TMP Rich Text untuk highlight angka penting
        txt_Sisi.text        = FormatStat("Sisi",         data.jumlahSisi);
        txt_Rusuk.text       = FormatStat("Rusuk",        data.jumlahRusuk);
        txt_TitikSudut.text  = FormatStat("Titik Sudut",  data.jumlahTitikSudut);

        // Isi teks Formula Panel
        txt_FormulaVolume.text = $"<size=85%>Volume:</size>\n" +
                                 $"<color=#F5A623><b>{data.rumusVolume}</b></color>";
        txt_FormulaLuas.text   = $"<size=85%>Luas Permukaan:</size>\n" +
                                 $"<color=#F5A623><b>{data.rumusLuasPermukaan}</b></color>";

        // Isi langkah-langkah rumus
        txt_Step1.text = data.stepVolume1;
        txt_Step2.text = data.stepVolume2;
        txt_Step3.text = data.stepVolume3;

        // Update status
        SetStatus(true, $"{data.shapeName} dipilih!");
    }

    /// <summary>
    /// Update status indicator (warna dot + label teks).
    /// </summary>
    public void SetStatus(bool isActive, string message)
    {
        txt_StatusLabel.text = message;

        Color targetColor = isActive ? ColorActive : ColorIdle;

        // Animasi perubahan warna dot
        img_StatusDot.DOColor(targetColor, 0.3f).SetLink(gameObject);

        // Matikan tween pulse lama sebelum memulai yang baru
        _dotPulseTween?.Kill();
        img_StatusDot.transform.DOKill();

        if (!isActive)
        {
            // Dot berdenyut saat idle (menunggu objek di-tap)
            _dotPulseTween = img_StatusDot.transform
                .DOScale(1.3f, 0.7f)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo)
                .SetLink(gameObject);
        }
        else
        {
            // Dot berhenti denyut, kembali ke ukuran normal
            img_StatusDot.transform
                .DOScale(1f, 0.2f)
                .SetEase(Ease.OutBack)
                .SetLink(gameObject);
        }
    }

    /// <summary>
    /// Tampilkan/sembunyikan Info Panel. Otomatis sembunyikan Formula Panel
    /// agar tidak tumpang tindih.
    /// </summary>
    public void ToggleInfoPanel()
    {
        _isInfoVisible = !_isInfoVisible;
        ShowPanel(panel_ShapeInfo, cg_ShapeInfo, _isInfoVisible);

        // Tutup formula jika info dibuka
        if (_isInfoVisible && _isFormulaVisible)
        {
            _isFormulaVisible = false;
            ShowPanel(panel_Formula, cg_Formula, false);
        }
    }

    /// <summary>
    /// Tampilkan/sembunyikan Formula Panel dengan animasi step-by-step.
    /// </summary>
    public void ToggleFormulaPanel()
    {
        _isFormulaVisible = !_isFormulaVisible;
        ShowPanel(panel_Formula, cg_Formula, _isFormulaVisible);

        // Tutup info jika formula dibuka
        if (_isFormulaVisible && _isInfoVisible)
        {
            _isInfoVisible = false;
            ShowPanel(panel_ShapeInfo, cg_ShapeInfo, false);
        }

        // Jika panel formula dibuka, animasikan step teks satu per satu
        if (_isFormulaVisible) AnimateFormulaSteps();
    }

    /// <summary>
    /// Reset semua panel ke state awal (tutup semua panel info).
    /// Dipanggil saat objek di-deselect atau tombol Reset ditekan.
    /// </summary>
    public void ResetUI()
    {
        if (_isInfoVisible)
        {
            _isInfoVisible = false;
            ShowPanel(panel_ShapeInfo, cg_ShapeInfo, false);
        }
        if (_isFormulaVisible)
        {
            _isFormulaVisible = false;
            ShowPanel(panel_Formula, cg_Formula, false);
        }
        SetStatus(false, "Tap objek untuk mulai");
    }

    // ─── Private Helpers ─────────────────────────────────────

    /// <summary>
    /// Inti animasi tampil/sembunyikan panel dengan DOTween.
    /// </summary>
    private void ShowPanel(RectTransform panel, CanvasGroup cg, bool show)
    {
        panel.DOKill();
        cg.DOKill();

        if (show)
        {
            panel.gameObject.SetActive(true);

            // Geser panel naik ke posisi visible
            panel.DOAnchorPosY(PANEL_VISIBLE_Y, panelAnimDuration)
                .SetEase(panelShowEase)
                .SetLink(gameObject);

            // Fade in
            cg.DOFade(1f, panelAnimDuration * 0.75f)
                .SetLink(gameObject);
        }
        else
        {
            // Geser panel turun ke posisi hidden
            panel.DOAnchorPosY(PANEL_HIDDEN_Y, panelAnimDuration)
                .SetEase(panelHideEase)
                .OnComplete(() => panel.gameObject.SetActive(false))
                .SetLink(gameObject);

            // Fade out lebih cepat dari geser
            cg.DOFade(0f, panelAnimDuration * 0.5f)
                .SetLink(gameObject);
        }
    }

    /// <summary>
    /// Animasikan setiap baris langkah rumus muncul satu per satu (fade in berurutan).
    /// Memberi efek "guru yang menjelaskan langkah demi langkah."
    /// </summary>
    private void AnimateFormulaSteps()
    {
        // Sembunyikan semua step terlebih dahulu
        SetTextAlpha(txt_Step1, 0f);
        SetTextAlpha(txt_Step2, 0f);
        SetTextAlpha(txt_Step3, 0f);

        _stepCoroutineTween?.Kill();

        // Munculkan berurutan menggunakan DOTween Sequence
        Sequence seq = DOTween.Sequence().SetLink(gameObject);

        seq.AppendInterval(panelAnimDuration); // tunggu panel selesai muncul dulu
        seq.Append(txt_Step1.DOFade(1f, 0.4f).SetEase(Ease.OutCubic));
        seq.AppendInterval(stepDelay);
        seq.Append(txt_Step2.DOFade(1f, 0.4f).SetEase(Ease.OutCubic));
        seq.AppendInterval(stepDelay);
        seq.Append(txt_Step3.DOFade(1f, 0.4f).SetEase(Ease.OutCubic));

        _stepCoroutineTween = seq;
    }

    private void SetPanelPositionImmediate(RectTransform rt, float y)
    {
        Vector2 pos = rt.anchoredPosition;
        pos.y = y;
        rt.anchoredPosition = pos;
    }

    private void SetTextAlpha(TextMeshProUGUI tmp, float alpha)
    {
        Color c = tmp.color;
        c.a = alpha;
        tmp.color = c;
    }

    /// <summary>
    /// Format teks statistik dengan Rich Text — label abu, angka kuning tebal.
    /// </summary>
    private string FormatStat(string label, int value)
    {
        return $"<color=#AAAAAA>{label}</color>   " +
               $"<color=#F5A623><b>{value}</b></color>";
    }
}