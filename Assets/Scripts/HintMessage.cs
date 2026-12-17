using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class HintMessage : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    public GameObject hintBox;
    public Text message;
    private bool displaying = true;
    private bool overIcon = false;
    public int objectType = 0;

    private Vector3 screenPoint;

    public GameObject theCanvas;
    public Sprite CursorBasic;
    public Sprite CursorHand;
    public Image CursorImage;

    public GameObject inventoryObject;
    public AudioSource audioPlayer;
    public bool magic = false;
    public bool spells = false;
    public bool left = true;
    public Text skillNameLabel;
    private int lastLabeledType = -1;

    public void OnPointerEnter(PointerEventData eventData)
    {
        overIcon = true;
        if (displaying == true)
        {
            if (CursorImage != null && CursorHand != null)
            {
                CursorImage.sprite = CursorHand;
            }
            hintBox.SetActive(true);
            if (left == true)
            {
                screenPoint.x = Input.mousePosition.x + Screen.width / 2.5f;
            }
            if (left == false)
            {
                screenPoint.x = Input.mousePosition.x - Screen.width / 2.5f;
            }
            screenPoint.y = Input.mousePosition.y;
            Canvas parentCanvas = GetComponentInParent<Canvas>();
            screenPoint.z = (parentCanvas != null && parentCanvas.renderMode == RenderMode.ScreenSpaceCamera) ? parentCanvas.planeDistance : 1f;
            hintBox.transform.position = Camera.main.ScreenToWorldPoint(screenPoint);
            MessageDisplay();
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (CursorImage != null && CursorBasic != null)
        {
            CursorImage.sprite = CursorBasic;
        }
        overIcon = false;
        hintBox.SetActive(false);
    }

    private void OnDisable()
    {
        overIcon = false;
        if (hintBox != null)
        {
            hintBox.SetActive(false);
        }
    }

    // Start is called before the first frame update
    void Start()
    {
        hintBox.SetActive(false);
        if (inventoryObject != null)
        {
            audioPlayer = inventoryObject.GetComponent<AudioSource>();
        }
        if (skillNameLabel == null)
        {
            Transform lbl = transform.Find("SkillNameLabel");
            if (lbl != null) skillNameLabel = lbl.GetComponent<Text>();
        }
        RefreshSkillLabel(true);
    }

    private void OnEnable()
    {
        RefreshSkillLabel(true);
    }

    public static string GetShortSkillName(int type)
    {
        switch (type)
        {
            case 20: return "Bão Lửa";
            case 21: return "Hồi Máu";
            case 22: return "Tàng Hình";
            case 23: return "Giáp Phép";
            case 24: return "Sức Mạnh";
            case 25: return "Cuồng Phong";
            case 30: return "Lốc Xoáy";
            case 31: return "Xoáy Lửa";
            case 32: return "Cầu Lửa";
            case 33: return "Nổ Lửa";
            case 34: return "Siêu Tân Tinh";
            case 35: return "Sóng Xung Kích";
            default: return "";
        }
    }

    public void RefreshSkillLabel(bool force = false)
    {
        if (skillNameLabel == null) return;
        if (!force && lastLabeledType == objectType) return;
        lastLabeledType = objectType;
        skillNameLabel.text = GetShortSkillName(objectType);
    }

    // Update is called once per frame
    void Update()
    {
        if (skillNameLabel != null && lastLabeledType != objectType)
        {
            RefreshSkillLabel(false);
        }
        if (overIcon == true)
        {
            if (Input.GetMouseButtonDown(0))
            {
                displaying = false;
                hintBox.SetActive(false);
                if (audioPlayer != null && inventoryObject != null)
                {
                    InventoryItems invAudio = inventoryObject.GetComponent<InventoryItems>();
                    if (invAudio != null && invAudio.selectSound != null)
                    {
                        audioPlayer.clip = invAudio.selectSound;
                        audioPlayer.Play();
                    }
                }
                if (magic == true)
                {
                    if (objectType >= 20 && inventoryObject != null)
                    {
                        InventoryItems inv = inventoryObject.GetComponent<InventoryItems>();
                        inv.selected = objectType - 20;
                        inv.set = true;
                        inv.setTwo = false;
                    }
                }
                if (spells == true)
                {
                    if (objectType >= 30 && inventoryObject != null)
                    {
                        InventoryItems inv = inventoryObject.GetComponent<InventoryItems>();
                        inv.selected = objectType - 30;
                        inv.setTwo = true;
                        inv.set = false;
                    }
                }
                // Eat Bread (14), Cheese (15), or Meat (16) to replenish Player Health (Video 217)
                if (!magic && !spells && inventoryObject != null)
                {
                    InventoryItems invFood = inventoryObject.GetComponent<InventoryItems>();
                    GameObject pObjFood = GameObject.FindGameObjectWithTag("Player");
                    if (objectType == 14 && InventoryItems.bread > 0)
                    {
                        SaveScript.playerHealth = Mathf.Min(1.0f, SaveScript.playerHealth + 0.08f);
                        InventoryItems.bread--;
                        if (InventoryItems.bread <= 0 && invFood != null) invFood.RemoveIcon(14);
                        if (pObjFood != null) CombatJuiceManager.SpawnDamagePopup(pObjFood.transform.position + Vector3.up * 2.1f, 8, CombatJuiceManager.PopupKind.Heal);
                    }
                    else if (objectType == 15 && InventoryItems.cheese > 0)
                    {
                        // Cheese restores Mana (+30%) instead of Health!
                        SaveScript.manaAmt = Mathf.Min(1.0f, SaveScript.manaAmt + 0.30f);
                        InventoryItems.cheese--;
                        if (InventoryItems.cheese <= 0 && invFood != null) invFood.RemoveIcon(15);
                        if (pObjFood != null) CombatJuiceManager.SpawnDamagePopup(pObjFood.transform.position + Vector3.up * 2.1f, 30, CombatJuiceManager.PopupKind.Mana);
                    }
                    else if (objectType == 16 && InventoryItems.meat > 0)
                    {
                        SaveScript.playerHealth = Mathf.Min(1.0f, SaveScript.playerHealth + 0.18f);
                        InventoryItems.meat--;
                        if (InventoryItems.meat <= 0 && invFood != null) invFood.RemoveIcon(16);
                        if (pObjFood != null) CombatJuiceManager.SpawnDamagePopup(pObjFood.transform.position + Vector3.up * 2.1f, 18, CombatJuiceManager.PopupKind.Heal);
                    }
                }
            }
        }
        if (Input.GetMouseButtonUp(0))
        {
            displaying = true;
        }
    }

    void MessageDisplay()
    {
        if (objectType == 0)
        {
            message.text = "Ô trống";
        }
        if (objectType == 1)
        {
            message.text = "<color=#FFE07A>" + InventoryItems.redMushrooms.ToString() + " Nấm Đỏ</color>\nNguyên liệu pha chế thuốc phép";
        }
        if (objectType == 2)
        {
            message.text = "<color=#FFE07A>" + InventoryItems.purpleMushrooms.ToString() + " Nấm Tím</color>\nNguyên liệu pha chế thuốc phép";
        }
        if (objectType == 3)
        {
            message.text = "<color=#FFE07A>" + InventoryItems.brownMushrooms.ToString() + " Nấm Nâu</color>\nNguyên liệu pha chế thuốc phép";
        }
        if (objectType == 4)
        {
            message.text = "<color=#FFE07A>" + InventoryItems.blueFlowers.ToString() + " Hoa Xanh</color>\nNguyên liệu pha chế thuốc phép";
        }
        if (objectType == 5)
        {
            message.text = "<color=#FFE07A>" + InventoryItems.redFlowers.ToString() + " Hoa Đỏ</color>\nNguyên liệu pha chế thuốc phép";
        }
        if (objectType == 6)
        {
            message.text = "<color=#FFE07A>" + InventoryItems.roots.ToString() + " Rễ Cổ Thụ</color>\nNguyên liệu pha chế thuốc phép";
        }
        if (objectType == 7)
        {
            message.text = "<color=#FFE07A>" + InventoryItems.leafDew.ToString() + " Sương Lá</color>\nNguyên liệu pha chế thuốc phép";
        }
        if (objectType == 8)
        {
            int k = Mathf.Max(InventoryItems.keyCount, InventoryItems.key ? 1 : 0);
            message.text = "<color=#FFE07A>" + k.ToString() + " Chìa Khóa Rương</color>\nMỗi chìa dùng để mở 1 rương báu";
        }
        if (objectType == 9)
        {
            message.text = "<color=#FFE07A>" + InventoryItems.dragonEgg.ToString() + " Trứng Rồng</color>\nNguyên liệu quý để pha chế thuốc phép";
        }
        if (objectType == 10)
        {
            message.text = "<color=#FFE07A>" + InventoryItems.bluePotion.ToString() + " Tinh Chất Lam</color>\nNguyên liệu pha chế thuốc phép";
        }
        if (objectType == 11)
        {
            message.text = "<color=#FFE07A>" + InventoryItems.purplePotion.ToString() + " Tinh Chất Tím</color>\nNguyên liệu pha chế thuốc phép";
        }
        if (objectType == 12)
        {
            message.text = "<color=#FFE07A>" + InventoryItems.greenPotion.ToString() + " Tinh Chất Lục</color>\nNguyên liệu pha chế thuốc phép";
        }
        if (objectType == 13)
        {
            message.text = "<color=#FFE07A>" + InventoryItems.redPotion.ToString() + " Tinh Chất Đỏ</color>\nNguyên liệu pha chế thuốc phép";
        }
        if (objectType == 14)
        {
            message.text = "<color=#FFE07A>" + InventoryItems.bread.ToString() + " Bánh Mì</color>\nBấm để ăn, hồi 8% Máu";
        }
        if (objectType == 15)
        {
            message.text = "<color=#8AF3FF>" + InventoryItems.cheese.ToString() + " Phô Mai</color>\nBấm để ăn, hồi 30% Mana";
        }
        if (objectType == 16)
        {
            message.text = "<color=#FFE07A>" + InventoryItems.meat.ToString() + " Thịt Nướng</color>\nBấm để ăn, hồi 18% Máu";
        }
        if (objectType == 17)
        {
            message.text = "<color=#8AF3FF>" + InventoryItems.aetherCore.ToString() + " Lõi Nhện Aether</color>\nMang cùng 2 Sách Phép và 1500 Vàng tới Thợ Rèn để rèn Aether Blade";
        }
        if (objectType == 20)
        {
            message.text = "<color=#FFE07A>Bão Lửa</color>\nBắn luồng lửa sao gây 60 sát thương bùng nổ (dùng 1 lần)";
        }
        if (objectType == 21)
        {
            message.text = "<color=#FFE07A>Hồi Máu</color>\nHồi đầy 100% Máu ngay lập tức";
        }
        if (objectType == 22)
        {
            message.text = "<color=#FFE07A>Tàng Hình</color>\nẨn thân khỏi kẻ địch và Boss trong 12 giây";
        }
        if (objectType == 23)
        {
            message.text = "<color=#FFE07A>Giáp Phép</color>\nGiảm 40% mọi sát thương nhận vào trong 12 giây";
        }
        if (objectType == 24)
        {
            message.text = "<color=#FFE07A>Sức Mạnh</color>\nTăng 30% sát thương từ mọi nguồn trong 15 giây";
        }
        if (objectType == 25)
        {
            message.text = "<color=#FFE07A>Cuồng Phong</color>\nTriệu hồi bão tố gây 100 sát thương diện rộng (công thức cao cấp)";
        }
        if (objectType == 30)
        {
            message.text = "<color=#8AF3FF>Lốc Xoáy</color>\nKhông chọn mục tiêu: bay thẳng tầm gần (-35%). Chọn mục tiêu: bám theo gây 4 sát thương/giây (16% Mana, hồi 10s)";
        }
        if (objectType == 31)
        {
            message.text = "<color=#8AF3FF>Xoáy Lửa</color>\nPhóng vòng xoáy lửa xuyên thẳng về phía trước, gây 25 sát thương (8% Mana, hồi 5s)";
        }
        if (objectType == 32)
        {
            message.text = "<color=#8AF3FF>Cầu Lửa</color>\nBắn cầu lửa truy đuổi mục tiêu, có thể bị quái khác cản đường, gây 22 sát thương (12% Mana, hồi 4s)";
        }
        if (objectType == 33)
        {
            message.text = "<color=#8AF3FF>Nổ Lửa</color>\nKích nổ cột lửa tại vị trí mục tiêu, gây 45 sát thương (14% Mana, hồi 10s)";
        }
        if (objectType == 34)
        {
            message.text = "<color=#8AF3FF>Siêu Tân Tinh</color>\nChiêu cuối kích nổ diện rộng tại mục tiêu đã khóa, gây 65 sát thương (22% Mana, hồi 16s)";
        }
        if (objectType == 35)
        {
            message.text = "<color=#8AF3FF>Sóng Xung Kích</color>\nTung sóng xung kích tại mục tiêu, gây 55 sát thương diện rộng (18% Mana, hồi 12s)";
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (theCanvas != null && !magic && !spells && objectType > 0 && objectType < 20 && theCanvas.activeInHierarchy)
        {
            CreatePotion cp = theCanvas.GetComponent<CreatePotion>();
            if (cp != null)
            {
                cp.TryAddIngredient(objectType);
            }
        }
    }
}
