global using AddressBookEntryTuple = (string Name, int World, int City, int Ward, int PropertyType, int Plot, int Apartment, bool ApartmentSubdivision, bool AliasEnabled, string Alias);
using ECommons.ExcelServices;
using Lifestream.Enums;
using Lifestream.GUI;
using Newtonsoft.Json;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;

namespace Lifestream.Data;
[Serializable]
public class AddressBookEntry
{
    private static JsonSerializerSettings JsonSerializerSettings = new()
    {
        DefaultValueHandling = DefaultValueHandling.Ignore,
    };

    internal Guid GUID = Guid.NewGuid();
    [DefaultValue("")] public string Name = "";
    public int World = 21;
    public ResidentialAetheryteKind City = ResidentialAetheryteKind.Uldah;
    public int Ward = 1;
    public PropertyType PropertyType;
    public int Plot = 1;
    public int Apartment = 1;
    public bool ApartmentSubdivision = false;
    [DefaultValue(false)] public bool AliasEnabled = false;
    [DefaultValue("")] public string Alias = "";

    public AddressBookEntryTuple AsTuple()
    {
        return (Name, World, (int)City, Ward, (int)PropertyType, Plot, Apartment, ApartmentSubdivision, AliasEnabled, Alias);
    }

    public static AddressBookEntry FromTuple(AddressBookEntryTuple tuple)
    {
        return new()
        {
            Name = tuple.Name,
            World = tuple.World,
            City = (ResidentialAetheryteKind)tuple.City,
            Alias = tuple.Alias,
            AliasEnabled = tuple.AliasEnabled,
            Apartment = tuple.Apartment,
            ApartmentSubdivision = tuple.ApartmentSubdivision,
            Plot = tuple.Plot,
            PropertyType = (PropertyType)tuple.PropertyType,
            Ward = tuple.Ward,
        };
    }

    public bool ShouldSerializeApartment() => PropertyType == PropertyType.Apartment;
    public bool ShouldSerializeApartmentSubdivision() => PropertyType == PropertyType.Apartment;
    public bool ShouldSerializePlot() => PropertyType == PropertyType.House;

    public string GetAddressString()
    {
        if(PropertyType == PropertyType.House)
        {
            return $"{GetAddressStringWard()} {Plot} 号";
        }
        if(PropertyType == PropertyType.Apartment)
        {
            return $"{GetAddressStringWard()}{(ApartmentSubdivision ? " 扩建区" : "")} 公寓 {Apartment} 号房";
        }
        return "";
    }

    public string GetAddressStringWard()
    {
        return $"{ExcelWorldHelper.GetName(World)}，{TabAddressBook.ResidentialNames.SafeSelect(City)}第 {Ward} 区";
    }

    public bool IsValid([NotNullWhen(false)] out string error)
    {
        if(Name == null)
        {
            error = "名称无效";
            return false;
        }
        if(!ExcelWorldHelper.GetPublicWorlds().Any(x => x.RowId == World))
        {
            error = "服务器 ID 无效";
            return false;
        }
        if(!Enum.GetValues<ResidentialAetheryteKind>().Contains(City))
        {
            error = "住宅区无效";
            return false;
        }
        if(Ward < 1 || Ward > 30)
        {
            error = "小区编号超出范围";
            return false;
        }
        if(Plot < 1 || Plot > 60)
        {
            error = "地皮编号超出范围";
            return false;
        }
        if(Apartment < 1)
        {
            error = "公寓房号超出范围";
            return false;
        }
        if(Name == null)
        {
            error = "别名无效";
            return false;
        }
        error = null;
        return true;
    }
}
