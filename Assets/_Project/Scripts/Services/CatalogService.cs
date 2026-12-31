// CatalogService.cs
//
// PLANEJADO - NAO COMPILAR AINDA.
//
// Responsabilidades futuras:
// - Carregar o catalogo de skins, asteroides, backgrounds, buffs e passe.
// - Definir precos em moedas.
// - Informar quais itens sao permanentes, consumiveis ou de temporada.
// - Expor eventos para a UI de loja e inventario.
// - Validar IDs comprados antes de permitir equipar.
//
// Estrutura sugerida:
// using System;
// using System.Collections.Generic;
// using UnityEngine;
//
// namespace SpaceScape.Services
// {
//     [Serializable]
//     public sealed class CatalogItemData
//     {
//         public string id;
//         public string displayName;
//         public CatalogItemType itemType;
//         public long price;
//         public bool isDefault;
//     }
//
//     public enum CatalogItemType
//     {
//         ShipSkin = 0,
//         AsteroidSkin = 1,
//         Background = 2,
//         Buff = 3,
//         SeasonPass = 4
//     }
//
//     public sealed class CatalogService
//     {
//         public event Action CatalogLoaded;
//
//         public void LoadCatalog()
//         {
//             // TODO: carregar ScriptableObjects ou configuracao remota.
//         }
//
//         public CatalogItemData GetItem(string itemId)
//         {
//             // TODO: consultar indice do catalogo.
//             return null;
//         }
//     }
// }
