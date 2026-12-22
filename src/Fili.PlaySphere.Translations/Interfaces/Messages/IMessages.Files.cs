namespace Fili.PlaySphere.Translations.Interfaces;

public partial interface IMessages
{
    /// <summary>Takes {0}: the store name.</summary>
    string Files_ChooseStoreFolder { get; }
    string Files_GameRoms { get; }
    /// <summary>Takes {0}: the ROM's file name.</summary>
    string Files_NoCoreCanPlay { get; }
    string Files_OpenRom { get; }
}
