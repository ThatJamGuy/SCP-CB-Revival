// Add more if necessary, currently accounts for the basics
public enum WearSlot { FullBody, Head, Hand }

public abstract class WearableBehavior : ItemBehavior {
    public abstract WearSlot slot { get; }
    public abstract float staminaModifier { get; }

    public override void OnDoubleClick(ItemData itemData) {
        InventorySystem.Instance.ToggleWearable(itemData);
    }

    public abstract void SetWorn(bool worn);

    // These are for player specific actions, unlike SetWorn which can be called by systems
    public virtual void OnPlayerEquipped() { }
    public virtual void OnPlayerRemoved() { }
}