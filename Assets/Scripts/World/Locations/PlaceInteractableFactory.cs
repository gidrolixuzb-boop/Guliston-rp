using System;
using UnityEngine;
using Guliston.Data;
using Guliston.Interaction;

namespace Guliston.World.Locations
{
    /// <summary>Joy turiga mos interaktiv turi.</summary>
    public enum PlaceInteractableKind
    {
        None = 0,
        Shop = 1,
        FuelStation = 2,
        RepairStation = 3
    }

    /// <summary>
    /// World JSON (guliston_world.json) dagi places[].type ni interaktiv turiga va do'kon turiga
    /// aylantiruvchi yordamchi (5-bosqich). Chunk prefablari hali yo'q bo'lsa ham ishlatiladi:
    ///  - Qo'lda: do'kon oldiga ShopInteractable qo'yiladi va Shop asseti biriktiriladi.
    ///  - Factory: kelajakda chunk prefabi yoki spawner joy uchun AttachTo(host, placeType, ...) chaqiradi.
    ///
    /// Sof moslashtirish jadvali (test qilinadi):
    ///  zapravka                         -> FuelStation (do'kon turi: Zapravka)
    ///  avtoservis                       -> RepairStation (do'kon turi: Avtoservis)
    ///  minimarket, savdo_markazi, bozor, sabzavot_qatori, dorixona -> Shop (Minimarket)
    ///  choyxona, kafe, osh_rastasi, lagmon_rastasi, somsa_rastasi, food_kort -> Shop (Choyxona)
    ///  avtosalon                        -> Shop (Avtosalon)
    ///  kiyim_dokoni                     -> Shop (KiyimDokoni)
    /// </summary>
    public static class PlaceInteractableFactory
    {
        /// <summary>Joy turini interaktiv turiga aylantiradi.</summary>
        public static PlaceInteractableKind ResolveKind(string placeType)
        {
            string type = NormalizePlaceType(placeType);
            if (type.Length == 0)
            {
                return PlaceInteractableKind.None;
            }

            if (type == "zapravka" || type == "yoqilgi" || type == "benzokolonka")
            {
                return PlaceInteractableKind.FuelStation;
            }

            if (type == "avtoservis" || type == "shinomontaj")
            {
                return PlaceInteractableKind.RepairStation;
            }

            if (ResolveShopType(type) != ShopType.Boshqa)
            {
                return PlaceInteractableKind.Shop;
            }

            return PlaceInteractableKind.None;
        }

        /// <summary>Joy turiga mos do'kon turi (mos kelmasa ShopType.Boshqa).</summary>
        public static ShopType ResolveShopType(string placeType)
        {
            string type = NormalizePlaceType(placeType);
            switch (type)
            {
                case "minimarket":
                case "savdo_markazi":
                case "bozor":
                case "sabzavot_qatori":
                case "dorixona":
                    return ShopType.Minimarket;

                case "choyxona":
                case "kafe":
                case "osh_rastasi":
                case "lagmon_rastasi":
                case "somsa_rastasi":
                case "food_kort":
                    return ShopType.Choyxona;

                case "avtosalon":
                    return ShopType.Avtosalon;

                case "avtoservis":
                    return ShopType.Avtoservis;

                case "kiyim_dokoni":
                    return ShopType.KiyimDokoni;

                case "zapravka":
                case "yoqilgi":
                case "benzokolonka":
                    return ShopType.Zapravka;

                default:
                    return ShopType.Boshqa;
            }
        }

        /// <summary>Do'kon turi uchun tavsiya etilgan asset nomi (Assets/Data/Places ostida).</summary>
        public static string GetShopAssetName(ShopType shopType)
        {
            switch (shopType)
            {
                case ShopType.Minimarket:
                    return "shop_minimarket";
                case ShopType.Choyxona:
                    return "shop_choyxona";
                case ShopType.Avtosalon:
                    return "shop_avtosalon";
                case ShopType.Avtoservis:
                    return "shop_avtoservis";
                case ShopType.KiyimDokoni:
                    return "shop_kiyim_dokoni";
                case ShopType.Zapravka:
                    return "shop_zapravka";
                default:
                    return "";
            }
        }

        /// <summary>
        /// Joy turiga mos interaktivni host obyektga qo'shadi va sozlaydi.
        /// dialogueLines berilsa, do'kon/xizmat bo'lmagan joylarda ham NPC dialogi qo'shiladi.
        /// Mos tur topilmasa null qaytaradi.
        /// </summary>
        public static InteractableBehaviour AttachTo(
            GameObject host,
            string placeType,
            ShopDefinition shop = null,
            float fuelPricePerLiter = 8000f,
            float repairPricePerPercent = 2000f,
            float serviceRange = 6f,
            string[] dialogueLines = null,
            string dialogueSpeaker = "Boshliq")
        {
            if (host == null)
            {
                return null;
            }

            PlaceInteractableKind kind = ResolveKind(placeType);
            switch (kind)
            {
                case PlaceInteractableKind.Shop:
                {
                    ShopInteractable interactable = host.AddComponent<ShopInteractable>();
                    interactable.Configure(shop);
                    if (shop == null)
                    {
                        Debug.LogWarning("[PlaceInteractableFactory] '" + placeType + "' uchun ShopDefinition berilmadi.");
                    }

                    return interactable;
                }

                case PlaceInteractableKind.FuelStation:
                {
                    FuelStationInteractable interactable = host.AddComponent<FuelStationInteractable>();
                    interactable.Configure(fuelPricePerLiter, serviceRange);
                    return interactable;
                }

                case PlaceInteractableKind.RepairStation:
                {
                    RepairStationInteractable interactable = host.AddComponent<RepairStationInteractable>();
                    interactable.Configure(repairPricePerPercent, serviceRange);
                    return interactable;
                }

                default:
                {
                    if (dialogueLines != null && dialogueLines.Length > 0)
                    {
                        NpcDialogueInteractable interactable = host.AddComponent<NpcDialogueInteractable>();
                        interactable.Configure(dialogueSpeaker, dialogueLines, false);
                        return interactable;
                    }

                    return null;
                }
            }
        }

        /// <summary>Joy turini kichik harflarga keltiradi: bo'shliq va '-' -> '_'.</summary>
        public static string NormalizePlaceType(string placeType)
        {
            if (string.IsNullOrEmpty(placeType))
            {
                return string.Empty;
            }

            string trimmed = placeType.Trim().ToLowerInvariant();
            char[] chars = trimmed.ToCharArray();
            for (int i = 0; i < chars.Length; i++)
            {
                if (chars[i] == ' ' || chars[i] == '-')
                {
                    chars[i] = '_';
                }
            }

            return new string(chars);
        }
    }
}
