# Bài 24: Shop và chọn nhân vật

**Nguyên tắc:** S, O · **Thời lượng:** 2–3 buổi · **Cần xong:** Bài 23

## Vì sao

Shop cũ có nền tảng tốt (`CharacterDatabase` là ScriptableObject, `ShopItemCard` chỉ hiển thị) nhưng:
- Luật sở hữu (giá 0 là có sẵn) và mua hàng nằm trong `UserProfileService`, chung với CRUD Firestore.
- Id là chỉ số mảng. Đổi thứ tự nhân vật trong asset làm hỏng hồ sơ đã lưu.
- `CharacterCatalog` chỉ là lớp bọc, sống nhờ nằm chung GameObject với `LobbyManager`.

## Kiến thức cần nắm

- **SRP:** `OwnershipPolicy` (luật sở hữu), `ShopService` (mua, chọn), `PlayerProfile` (dữ liệu), `ICharacterCatalog`
  (giá và id), phần hình ảnh (icon, prefab, material) ở Data.
- **OCP theo dữ liệu:** thêm nhân vật hay màu da chỉ thêm phần tử vào asset, không sửa code.
- Tách **dữ liệu luật** (id, giá) khỏi **dữ liệu hình ảnh** (sprite, prefab): Core cần cái thứ nhất, UI/Gameplay cần cả
  hai.

## Thiết kế

```csharp
// Core/Profile
namespace QuizRun.Core.Profile
{
    public sealed class SkinEntry
    {
        public SkinEntry(string id, int price);
        public string Id { get; }
        public int Price { get; }
    }

    public sealed class CharacterEntry
    {
        public CharacterEntry(string id, int price, IReadOnlyList<SkinEntry> skins);   // ≥ 1 skin, skin đầu giá 0
        public string Id { get; }  public int Price { get; }  public IReadOnlyList<SkinEntry> Skins { get; }
        public SkinEntry DefaultSkin { get; }
        public bool TryGetSkin(string skinId, out SkinEntry skin);
    }

    public interface ICharacterCatalog
    {
        IReadOnlyList<CharacterEntry> Characters { get; }
        CharacterEntry Default { get; }                     // nhân vật giá 0 đầu tiên
        bool TryGet(string characterId, out CharacterEntry entry);
    }

    public static class OwnershipPolicy
    {
        public static bool Owns(PlayerProfile profile, CharacterEntry character);              // giá 0 hoặc đã mua
        // phải có nhân vật trước
        public static bool Owns(PlayerProfile profile, CharacterEntry character, SkinEntry skin);
    }

    public enum PurchaseResult { Success, NotEnoughCoins, AlreadyOwned, InvalidItem, CharacterLocked }

    public readonly struct CharacterSelection
    {
        public CharacterSelection(string characterId, string skinId);
        /* get */
    }

    public sealed class ShopService
    {
        public ShopService(PlayerProfile profile, ICharacterCatalog catalog, IProfileRepository repository);
        public PurchaseResult BuyCharacter(string characterId);
        public PurchaseResult BuySkin(string characterId, string skinId);
        public bool SelectCharacter(string characterId);           // phải sở hữu
        public bool SelectSkin(string characterId, string skinId);
        public CharacterSelection GetSelection();                  // hồ sơ trỏ tới id không còn tồn tại → dùng mặc định
        // mỗi lần mua/chọn thành công → repository.Save
    }
}

// Data
namespace QuizRun.Data
{
    public interface ICharacterVisuals
    {
        bool TryGet(string characterId, out CharacterVisual visual);
        bool TryGetSkin(string characterId, string skinId, out SkinVisual visual);
    }
    // CharacterVisual: DisplayName, Icon, Prefab (GameObject). SkinVisual: DisplayName, Icon, Material.

    [CreateAssetMenu(menuName = "QuizRun/Character Catalog", fileName = "CharacterCatalog")]
    public sealed class CharacterCatalogAsset : ScriptableObject, ICharacterVisuals
    {
        public ICharacterCatalog CreateCatalog();
        // OnValidate: id trống/trùng, skin đầu có giá khác 0
    }
}

// UI/Shop
namespace QuizRun.UI.Shop
{
    public enum CardState { Owned, Selected, Buy, NotEnoughCoins, Locked }   // ý tưởng giống CardState cũ
    public readonly struct ShopCardData
    {
        public ShopCardData(string name, Sprite icon, int price, CardState state);
        /* get */
    }
    // ShopView tự dựng các thẻ (ShopCardView, MonoBehaviour) từ danh sách ShopCardData
    public interface IShopView
    {
        void SetCoins(int coins);
        void ShowCharacters(IReadOnlyList<ShopCardData> cards);
        void ShowSkins(string characterName, IReadOnlyList<ShopCardData> cards);
        void ShowStatus(string message);
        void AskConfirm(string message, Action onYes);
        event Action<int> CardClicked;      // index trong danh sách đang hiện
        event Action CharactersTabClicked;
        event Action SkinsTabClicked;
        event Action<int> SkinCharacterStepped;   // -1 / +1
        event Action BackClicked;
    }
    public sealed class ShopPresenter : IDisposable
    {
        public ShopPresenter(ShopService shop, ICharacterCatalog catalog, ICharacterVisuals visuals,
            PlayerProfile profile, IShopView view, ISceneLoader scenes);
    }
}

// Gameplay/Runner
namespace QuizRun.Gameplay.Runner
{
    // sharedMaterials, slot cấu hình được
    public sealed class RunnerSkinApplier : MonoBehaviour { public void Apply(Material skin); }
}

// Bootstrap: ShopInstaller (scene Shop2); RaceInstaller lấy ShopService.GetSelection() → prefab + material của nhân vật
// đã chọn
```

Đưa `CharacterCatalogAsset` và `ShopService` vào `AppServices`. Chép thông tin nhân vật/màu da từ
`Assets/Resources/CharacterDatabase.asset` cũ sang asset mới, đặt id dạng chuỗi (`"cat"`, `"cat_orange"`...). Tạo prefab
nhân vật mới cho mỗi nhân vật trong `Prefabs2`.

## Ràng buộc

- Không dùng chỉ số mảng làm id ở bất kỳ đâu.
- `ShopPresenter` không tự tính giá hay sở hữu; hỏi `OwnershipPolicy`/`ShopService`.
- Shop không truy cập Firebase, không có `async`.

## Test bắt buộc

- `OwnershipPolicy`: giá 0 luôn sở hữu; chưa mua → không; màu da của nhân vật chưa có → không.
- `ShopService` (dùng `InMemoryProfileRepository` đếm `Save`):
  - Mua thành công: trừ xu, thêm vào hồ sơ, lưu một lần.
  - Thiếu xu → `NotEnoughCoins`, không trừ, không lưu.
  - Mua lại → `AlreadyOwned`.
  - Mua skin khi chưa có nhân vật → `CharacterLocked`.
  - Id lạ → `InvalidItem`.
  - Chọn nhân vật chưa có → false.
  - Hồ sơ trỏ tới nhân vật đã bị xóa khỏi catalog → `GetSelection` trả mặc định.
- `CharacterEntry`: skin đầu giá khác 0 ném lỗi.
- **Test dữ liệu:** `CharacterCatalogAsset` thật có id không trùng và tạo được catalog không lỗi.
- `ShopPresenter` với view giả: bấm thẻ nhân vật chưa mua đủ xu → `AskConfirm`; xác nhận → `SetCoins` cập nhật.

## Kiểm tra trong Unity

Scene `Shop2`: hai tab, mua được khi đủ xu, không mua được khi thiếu, chọn được màu da; vào `Race2` thấy đúng nhân vật
và màu đã chọn. Đổi thứ tự nhân vật trong asset: hồ sơ cũ vẫn đúng.

## Câu hỏi suy ngẫm

1. Thêm nhân vật mới cần sửa file code nào?
2. Vì sao Core không biết `Sprite` của nhân vật? Lợi ích cụ thể với test là gì?
3. `ShopService.GetSelection()` xử lý dữ liệu cũ không hợp lệ. Vì sao việc này thuộc về service mà không thuộc về
   `PlayerProfile`?

## Nộp bài

`Nộp bài 24`.
