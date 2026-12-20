using UnityEngine;

[RequireComponent(typeof(TextMesh))]
[ExecuteAlways]
public sealed class Scene01ControlsBoard : MonoBehaviour
{
    public enum Section { Title, Movement, Stamina }
    public Section section;
    bool english;
    void OnEnable() { Font.textureRebuilt += UpdateAtlas; Refresh(); }
    void OnDisable() { Font.textureRebuilt -= UpdateAtlas; }
    void UpdateAtlas(Font font)
    {
        var renderer = GetComponent<Renderer>();
        if (font && font == GetComponent<TextMesh>().font && renderer.sharedMaterial) renderer.sharedMaterial.mainTexture = font.material.mainTexture;
    }
    void Update() { if (english != HucerSettings.English) Refresh(); }
    public void Refresh()
    {
        english = HucerSettings.English;
        string vi, en;
        if (section == Section.Title)
        { vi = "HƯỚNG DẪN CHƠI"; en = "HOW TO PLAY"; }
        else if (section == Section.Movement)
        {
            vi = "W A S D  :  Di chuyển\nCHUỘT  :  Lia camera\nE  :  Tương tác đồ vật\nTAB  :  Hiển thị balô";
            en = "W A S D  :  Move\nMOUSE  :  Look around\nE  :  Interact with objects\nTAB  :  Show backpack";
        }
        else
        {
            vi = "SHIFT  :  Giữ để chạy nhanh\nTHỂ LỰC  :  Chạy liên tục ~8 giây\nNghỉ 1 giây, hồi đầy trong 5 giây.\nThanh hiện khi chạy / đang hồi.\nĐầy 2 giây : thanh mờ dần.";
            en = "SHIFT  :  Hold to sprint\nSTAMINA  :  ~8 seconds of sprinting\nRest 1 second, refill in 5 seconds.\nShown while sprinting / recovering.\nFull for 2 seconds : fades away.";
        }
        GetComponent<TextMesh>().text = english ? en : vi;
        UpdateAtlas(GetComponent<TextMesh>().font);
    }
}
