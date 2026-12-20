using System;
using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public sealed class RadialInventoryHUD : MonoBehaviour
{
    public const int SlotCount = 12;
    public bool IsOpen { get; private set; }
    public int SelectedSlot { get; private set; } = -1;
    public string SelectedItemId => SelectedSlot >= 0 && SelectedSlot < player.Inventory.Count
        ? player.Inventory[SelectedSlot] : null;

    [Serializable] public sealed class Item
    {
        public string id, name, description, icon, nameEn, descriptionEn;
        [NonSerialized] public Texture2D image;
    }
    [Serializable] sealed class Catalog { public Item[] items; }
    MinhPlayerController player;
    Texture2D wheel, selected, fallback;
    Font regular, semibold;
    Item[] items;
    GUIStyle title, heading, body, small, number;
    static readonly Color Ivory = new Color32(232,228,207,255);
    static readonly Color Muted = new Color32(171,175,156,255);
    static readonly Color Gold = new Color32(230,215,157,255);
    float Scale => Mathf.Min(Screen.width / 1200f, Screen.height / 1080f);

    void Awake()
    {
        player = GetComponent<MinhPlayerController>();
        wheel = Resources.Load<Texture2D>("BackpackHUD/wheel");
        selected = Resources.Load<Texture2D>("BackpackHUD/selected");
        fallback = Resources.Load<Texture2D>("BackpackHUD/item");
        regular = Resources.Load<Font>("BackpackHUD/BeVietnamPro-Regular");
        semibold = Resources.Load<Font>("BackpackHUD/BeVietnamPro-SemiBold");
        var catalog = Resources.Load<TextAsset>("BackpackHUD/items");
        items = catalog ? JsonUtility.FromJson<Catalog>(catalog.text).items : new Item[0];
        foreach (var item in items) item.image = Resources.Load<Texture2D>("BackpackHUD/" + item.icon);
    }

    public void SetOpen(bool open)
    {
        if (open && (player.IsPaused || !player.GameplayInputEnabled)) return;
        if (IsOpen == open) return;
        IsOpen = open;
        SelectedSlot = -1;
        Cursor.lockState = open || !player.GameplayInputEnabled ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = Cursor.lockState != CursorLockMode.Locked;
        if (open && Mouse.current != null)
            Mouse.current.WarpCursorPosition(new Vector2(Screen.width / 2f, Screen.height / 2f));
    }

    // Offset is in screen coordinates: positive y points up. The middle is a neutral zone.
    public static int SlotFromDirection(Vector2 offset, float deadZone)
    {
        if (offset.sqrMagnitude <= deadZone * deadZone) return -1;
        float angle = Mathf.Repeat(Mathf.Atan2(offset.x, offset.y) * Mathf.Rad2Deg + 15, 360);
        return Mathf.FloorToInt(angle / 30) % SlotCount;
    }

    public void UpdatePointer(Vector2 screenPosition)
    {
        SelectedSlot = SlotFromDirection(screenPosition - new Vector2(Screen.width / 2f, Screen.height / 2f), 85 * Scale);
    }

    void OnDisable() { if (IsOpen) SetOpen(false); }

    internal string DisplayName(string id){var i=FindItem(id);return HucerSettings.English?i?.nameEn??i?.name:i?.name;}
    Item FindItem(string id) => Array.Find(items, item => item.id == id);

    void InitializeStyles()
    {
        GUIStyle Style(int size, Font font, Color color) => new GUIStyle(GUI.skin.label)
        {
            font = font, fontSize = size, alignment = TextAnchor.MiddleCenter,
            wordWrap = true, normal = { textColor = color }
        };
        title = Style(30, semibold, Ivory);
        heading = Style(24, semibold, Ivory);
        body = Style(18, regular, Ivory);
        small = Style(17, regular, Muted);
        number = Style(14, regular, Muted);
    }

    void OnGUI()
    {
        if (!IsOpen || player.IsPaused || !player.view || !player.view.enabled) return;
        if (title == null) InitializeStyles();
        Matrix4x4 oldMatrix = GUI.matrix;
        Color oldColor = GUI.color;
        GUI.color = new Color(0.025f, .035f, .025f, .7f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = Color.white;
        float scale = Scale;
        GUI.matrix = Matrix4x4.TRS(new Vector3(Screen.width / 2f, Screen.height / 2f, 0), Quaternion.identity, new Vector3(scale, scale, 1));
        GUI.Label(new Rect(-250,-477,500,48), HucerSettings.Text("BA LÔ","BACKPACK"), title);
        GUI.Label(new Rect(-250,-429,500,30), player.Inventory.Count + HucerSettings.Text(" / 12 Ô ĐỒ"," / 12 SLOTS"), small);
        var rect = new Rect(-384,-384,768,768);
        GUI.DrawTexture(rect, wheel);
        if (SelectedSlot >= 0)
        {
            Matrix4x4 beforeRotate = GUI.matrix;
            GUI.matrix = beforeRotate * Matrix4x4.Rotate(Quaternion.Euler(0, 0, SelectedSlot * 30));
            GUI.DrawTexture(rect, selected);
            GUI.matrix = beforeRotate;
        }
        for (int i = 0; i < SlotCount; i++)
        {
            float angle = i * 30 * Mathf.Deg2Rad;
            Vector2 direction = new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle));
            Vector2 location = direction * 268;
            if (i < player.Inventory.Count)
            {
                Item item = FindItem(player.Inventory[i]);
                GUI.DrawTexture(new Rect(location.x-47,location.y-47,94,94), item?.image ? item.image : fallback, ScaleMode.ScaleToFit);
            }
            else
            {
                GUI.color = i == SelectedSlot ? Gold : new Color(.46f,.49f,.42f,.6f);
                GUI.DrawTexture(new Rect(location.x-7,location.y-1,14,2),Texture2D.whiteTexture);
                GUI.color = Color.white;
            }
            location = direction * 337;
            number.normal.textColor = i == SelectedSlot ? Gold : Muted;
            GUI.Label(new Rect(location.x-18,location.y-12,36,24),(i+1).ToString("00"),number);
        }
        string id = SelectedItemId;
        if (id != null)
        {
            Item item = FindItem(id);
            GUI.Label(new Rect(-120,-140,240,28),HucerSettings.Text("Ô ","SLOT ") + (SelectedSlot+1).ToString("00"),small);
            GUI.DrawTexture(new Rect(-65,-113,130,130),item?.image ? item.image : fallback,ScaleMode.ScaleToFit);
            GUI.Label(new Rect(-143,20,286,48),(HucerSettings.English?item?.nameEn:item?.name) ?? HucerSettings.Text("VẬT PHẨM","ITEM"),heading);
            GUI.Label(new Rect(-130,68,260,84),(HucerSettings.English?item?.descriptionEn:item?.description) ?? HucerSettings.Text("Vật phẩm đang có trong ba lô.","An item in your backpack."),body);
        }
        else
        {
            GUI.Label(new Rect(-140,-54,280,50),SelectedSlot < 0 ? HucerSettings.Text("CHỌN VẬT PHẨM","SELECT AN ITEM") : HucerSettings.Text("Ô TRỐNG","EMPTY SLOT"),heading);
            GUI.Label(new Rect(-126,6,252,75),SelectedSlot < 0 ? HucerSettings.Text("Di chuột theo hướng\ncủa ô muốn xem.","Point toward a slot\nto inspect it.") : HucerSettings.Text("Chưa có vật phẩm\ntrong ô này.","There is no item\nin this slot."),body);
        }
        GUI.Label(new Rect(-400,412,800,34),HucerSettings.Text("CHUỘT TRÁI  ·  CẦM ĐỒ     /     CHỌN LẠI  ·  CẤT ĐỒ","CLICK  ·  EQUIP     /     CLICK AGAIN  ·  PUT AWAY"),small);
        GUI.Label(new Rect(-400,454,800,34),HucerSettings.Text("[ TAB ]  ĐÓNG BA LÔ     /     [ ESC ]  QUAY LẠI","[ TAB ]  CLOSE BACKPACK     /     [ ESC ]  BACK"),small);
        GUI.matrix = oldMatrix;
        GUI.color = oldColor;
    }
}
