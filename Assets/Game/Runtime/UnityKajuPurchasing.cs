using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using RocketRaja.Core;
using UnityEngine;
using UnityEngine.Purchasing;

namespace RocketRaja
{
    /// <summary>Unity IAP 5 adapter. Nothing initializes it until an authenticated authority is configured.</summary>
    public sealed class UnityKajuPurchasing : IDisposable
    {
        readonly RedesignCatalog catalog;
        readonly IPremiumFulfillmentClient authority;
        readonly Func<PremiumIdentity> identity;
        readonly Dictionary<string, Product> products = new Dictionary<string, Product>(StringComparer.Ordinal);
        readonly PremiumFulfillmentCoordinator fulfillment;
        StoreController store;
        bool disposed, connected, connecting, checkoutOpen, restoring, needsRecovery;
        public bool Busy => checkoutOpen || restoring || fulfillment.IsBusy;
        public string Status { get; private set; } = "Purchases are unavailable in this build.";
        public event Action Changed;
        public UnityKajuPurchasing(RedesignCatalog catalog, IPremiumFulfillmentClient authority, Func<PremiumIdentity> identity)
        { this.catalog = catalog; this.authority = authority; this.identity = identity; fulfillment = new PremiumFulfillmentCoordinator(catalog, authority, identity, () => !disposed); }
        void SetStatus(string value) { if (disposed) return; Status = value; Changed?.Invoke(); }
        bool HasOwner => !string.IsNullOrEmpty(identity()?.Uid) && !string.IsNullOrEmpty(identity()?.SessionKey);
        public string LocalizedPrice(string id) => products.TryGetValue(id, out var product) && product.availableToPurchase ? product.metadata.localizedPriceString : null;
        public bool CanReview(string id) => !disposed && connected && !Busy && LocalizedPrice(id) != null;
        public bool CanPurchase(string id) => CanReview(id) && !needsRecovery && authority?.Configured == true && HasOwner;
        public async Task InitializeAsync()
        {
            if (disposed) throw new ObjectDisposedException(nameof(UnityKajuPurchasing));
            if (Application.platform != RuntimePlatform.Android || authority?.Configured != true) { SetStatus("Purchases are unavailable in this build."); return; }
            if (connecting || connected && Busy) return;
            if (connected)
            {
                try { FetchProducts(); }
                catch (Exception) { ProductsFailed(null); }
                return;
            }
            if (store == null)
            {
                store = UnityIAPServices.StoreController(GooglePlay.Name);
                store.OnStoreConnected += Connected;
                store.OnStoreDisconnected += Disconnected;
                store.OnProductsFetched += ProductsFetched;
                store.OnProductsFetchFailed += ProductsFailed;
                store.OnPurchasePending += PurchasePending;
                store.OnPurchaseConfirmed += PurchaseConfirmed;
                store.OnPurchaseFailed += PurchaseFailed;
                store.OnPurchaseDeferred += PurchaseDeferred;
                store.OnPurchasesFetched += PurchasesFetched;
                store.OnPurchasesFetchFailed += PurchasesFailed;
                store.ProcessPendingOrdersOnPurchasesFetched(false);
            }
            SetStatus("Connecting to Google Play…");
            connecting = true;
            try { await store.Connect(); }
            catch (Exception) { SetStatus("Google Play is unavailable. Reconnect and retry."); }
            finally { connecting = false; }
        }
        void Connected()
        {
            if (disposed) return;
            connected = true;
            FetchProducts();
        }
        void FetchProducts()
        {
            products.Clear();
            SetStatus("Loading Google Play prices…");
            store.FetchProducts(catalog.Packs.Select(p => new ProductDefinition(p.id, ProductType.Consumable)).ToList());
        }
        void Disconnected(StoreConnectionFailureDescription _)
        {
            connected = false;
            restoring = false;
            checkoutOpen = false;
            products.Clear();
            SetStatus("Google Play disconnected. Reopen Shop to retry.");
        }
        void ProductsFetched(List<Product> fetched)
        {
            if (disposed) return;
            products.Clear();
            foreach (var product in fetched) if (catalog.Packs.Any(p => p.id == product.uSku) && product.type == ProductType.Consumable) products[product.uSku] = product;
            SetStatus(products.Count == catalog.Packs.Count ? "Ready" : "Some packs are unavailable from Google Play.");
            if (HasOwner) FetchPurchases();
        }
        void ProductsFailed(ProductFetchFailed _) => SetStatus("Pack prices could not be loaded. Reconnect and retry.");
        public bool Purchase(string id)
        {
            if (!CanPurchase(id)) return false;
            var owner = identity();
            if (store.GooglePlayStoreExtendedService == null) { SetStatus("Google Play purchase service is unavailable."); return false; }
            store.GooglePlayStoreExtendedService.SetObfuscatedAccountId(owner.ObfuscatedAccountId);
            checkoutOpen = true; SetStatus("Waiting for Google Play…");
            try { store.PurchaseProduct(products[id]); return true; }
            catch (Exception) { checkoutOpen = false; SetStatus("The purchase could not start. No KK was granted."); return false; }
        }
        async void PurchasePending(PendingOrder order)
        {
            if (disposed) return;
            checkoutOpen = false;
            var owner = identity();
            string token = order?.Info?.Google?.PurchaseToken;
            var items = order?.CartOrdered?.Items();
            if (owner == null || items == null || items.Count != 1 || items[0].Quantity != 1 || string.IsNullOrEmpty(token))
            { SetStatus("This purchase could not be matched to this installation."); return; }
            string sku = items[0].Product.uSku;
            if (!catalog.Packs.Any(p => p.id == sku) || order.Info.Google.ObfuscatedAccountId != owner.ObfuscatedAccountId)
            { SetStatus("This purchase belongs to a different game installation."); return; }
            try
            {
                var delivery = fulfillment.FulfillAsync(owner, sku, token, () => {
                    SetStatus("Kaju Katli delivered. Finishing Google Play confirmation…");
                    store.ConfirmPurchase(order);
                });
                if (!delivery.IsCompleted) SetStatus("Verifying your purchase…");
                await delivery;
            }
            catch (PremiumServiceException error) when (error.Code == "purchase-invalid" || error.Code == "purchase-mismatch")
            { SetStatus("Google Play could not verify this purchase."); }
            catch (Exception) { needsRecovery = true; SetStatus("Delivery is pending. Reopen Shop to retry."); }
            finally { if (!disposed) Changed?.Invoke(); }
        }
        void PurchaseConfirmed(Order order)
        {
            checkoutOpen = false;
            if (order is ConfirmedOrder) SetStatus("Purchase complete.");
            else { needsRecovery = true; SetStatus("KK delivered. Reopen Shop to finish Google Play confirmation."); }
        }
        void PurchaseFailed(FailedOrder order)
        {
            checkoutOpen = false;
            SetStatus(order.FailureReason == PurchaseFailureReason.UserCancelled ? "Purchase canceled." : "The purchase did not complete. Retry from the shop.");
        }
        void PurchaseDeferred(DeferredOrder _) { checkoutOpen = false; SetStatus("Payment pending. KK arrives after Google Play verifies payment."); }
        void PurchasesFetched(Orders orders)
        {
            if (disposed) return;
            restoring = false;
            needsRecovery = false;
            foreach (var pending in orders.PendingOrders) PurchasePending(pending);
            // Confirmed consumables are restored from the authority, never granted from this callback.
            Changed?.Invoke();
        }
        void PurchasesFailed(PurchasesFetchFailureDescription _)
        {
            restoring = false;
            needsRecovery = true;
            SetStatus("Pending purchases could not be checked. Reopen Shop to retry.");
        }
        void FetchPurchases()
        {
            if (restoring || checkoutOpen || fulfillment.IsBusy) return;
            restoring = true;
            try { store.FetchPurchases(); }
            catch (Exception) { PurchasesFailed(null); }
            if (!disposed) Changed?.Invoke();
        }
        public async Task RestoreAsync()
        {
            var owner = identity();
            if (disposed || !connected || Busy || owner == null || authority?.Configured != true) return;
            restoring = true;
            try { await authority.ReconcileWalletAsync(owner); }
            catch (Exception) { needsRecovery = true; SetStatus("KK could not be checked. Reopen Shop to retry."); return; }
            finally { restoring = false; if (!disposed) Changed?.Invoke(); }
            if (!disposed && owner.Same(identity())) FetchPurchases();
        }
        public void Dispose()
        {
            if (disposed) return; disposed = true;
            if (store == null) return;
            store.OnStoreConnected -= Connected; store.OnStoreDisconnected -= Disconnected;
            store.OnProductsFetched -= ProductsFetched; store.OnProductsFetchFailed -= ProductsFailed;
            store.OnPurchasePending -= PurchasePending; store.OnPurchaseConfirmed -= PurchaseConfirmed;
            store.OnPurchaseFailed -= PurchaseFailed; store.OnPurchaseDeferred -= PurchaseDeferred;
            store.OnPurchasesFetched -= PurchasesFetched; store.OnPurchasesFetchFailed -= PurchasesFailed;
        }
    }
}
