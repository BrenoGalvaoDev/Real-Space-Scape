// PurchaseService.cs
//
// PLANEJADO - NAO COMPILAR AINDA.
//
// Responsabilidades futuras:
// - Integrar o Unity IAP com o Google Play Billing.
// - Consultar produtos e precos localizados.
// - Comprar pacotes de moedas como produtos consumiveis.
// - Tratar compras pendentes, canceladas e restauracao.
// - Garantir idempotencia usando purchase token/order ID.
// - Validar recibos no servidor antes de conceder moedas.
// - Integrar a assinatura mensal futura.
//
// Regra importante:
// O cliente nunca deve ser a autoridade final para conceder moedas compradas.
// O backend valida a compra e registra a transacao antes de liberar o saldo.
//
// Estrutura sugerida:
// using System;
// using UnityEngine.Purchasing;
//
// namespace SpaceScape.Services
// {
//     public sealed class PurchaseService : IStoreListener
//     {
//         public event Action<string> PurchaseSucceeded;
//         public event Action<string> PurchaseFailed;
//         public event Action StoreInitialized;
//
//         public void Initialize(ConfigurationBuilder builder)
//         {
//             // TODO: adicionar produtos consumiveis e assinaturas.
//             // TODO: iniciar UnityPurchasing.Initialize(this, builder).
//         }
//
//         public PurchaseProcessingResult ProcessPurchase(PurchaseEventArgs args)
//         {
//             // TODO: enviar recibo para o backend.
//             // TODO: conceder moeda somente apos validacao.
//             // TODO: marcar transacao como processada.
//             return PurchaseProcessingResult.Complete;
//         }
//
//         public void OnInitializeFailed(InitializationFailureArgs error)
//         {
//             // TODO: apresentar erro para a UI.
//         }
//
//         public void OnPurchaseFailed(Product product, PurchaseFailureReason reason)
//         {
//             PurchaseFailed?.Invoke(product.definition.id);
//         }
//     }
// }
