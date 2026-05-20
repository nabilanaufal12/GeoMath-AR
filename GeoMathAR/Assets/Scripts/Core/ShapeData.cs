// =============================================================
//  FILE: ShapeData.cs
//  PATH: Assets/Scripts/Core/ShapeData.cs
//  DESC: ScriptableObject sebagai "database" per bangun ruang.
//        Buat asset baru via klik kanan di Project → 
//        Create → GeoMath → Shape Data
// =============================================================

using UnityEngine;

[CreateAssetMenu(fileName = "Data_Balok", menuName = "GeoMath/Shape Data")]
public class ShapeData : ScriptableObject
{
    [Header("── Identitas ──────────────────────────────")]
    public string shapeName        = "Balok";
    [TextArea(2, 4)]
    public string shapeDescription = "Bangun ruang sisi datar dengan 6 sisi berbentuk persegi panjang.";

    [Header("── Properti Geometri ──────────────────────")]
    public int jumlahSisi        = 6;
    public int jumlahRusuk       = 12;
    public int jumlahTitikSudut  = 8;

    [Header("── Rumus ────────────────────────────────────")]
    public string rumusVolume         = "V = p × l × t";
    public string rumusLuasPermukaan  = "LP = 2(pl + pt + lt)";

    [Header("── Langkah Rumus Volume (Step-by-Step) ─────")]
    [TextArea(1, 3)]
    public string stepVolume1 = "① Hitung Luas Alas\n   Alas = p × l";
    [TextArea(1, 3)]
    public string stepVolume2 = "② Kalikan dengan Tinggi\n   Alas × t";
    [TextArea(1, 3)]
    public string stepVolume3 = "③ Hasil Akhir\n   V = p × l × t";

    [Header("── Tema Warna ───────────────────────────────")]
    public Color accentColor = new Color(0.96f, 0.65f, 0.14f, 1f); // #F5A623 - kuning
}