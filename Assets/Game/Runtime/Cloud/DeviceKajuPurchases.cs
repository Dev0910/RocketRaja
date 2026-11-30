using System;
using System.IO;
using System.Threading.Tasks;
using Firebase;
using Firebase.AppCheck;
using Firebase.Auth;
using RocketRaja.Core;
using UnityEngine;

namespace RocketRaja.Cloud
{
    /// <summary>Google Play billing for a local gameplay session with a separate, install-bound identity.</summary>
    internal sealed class DeviceKajuPurchases : IPremiumFulfillmentClient, IDisposable
    {
        internal const string ConfigResource = "RocketRajaGooglePlayBilling";
        const string FirebaseAppName = "RocketRajaPurchases";
        const string AndroidPackage = "com.diwali.fireworkstycoon.dev";
        [Serializable] sealed class BillingConfig { public string endpoint; }

        readonly RedesignRuntimeDriver driver;
        readonly RedesignLifecycle session;
        readonly PremiumHttpTransport transport;
        readonly UnityKajuPurchasing store;
        FirebaseAuth auth;
        FirebaseApp app;
        string installId, status;
        bool opening, working, disposed;
        Natural minimumRevision = Natural.Zero;

        internal event Action Changed;
        public bool Configured => !disposed && transport.Configured;
        internal string Status => status ?? store.Status;
        bool Current => !disposed && driver && driver.Session == session;
        bool CanSave => Current && driver.PresentationForeground && session.CanMutate && !session.Engine.State.requiresDrawReconciliation;
        internal bool CanReview(string sku) => CanSave && !opening && !working && store.CanReview(sku);
        internal string Price(string sku) => store.LocalizedPrice(sku);

        internal static DeviceKajuPurchases Create(RedesignRuntimeDriver driver)
        {
            if (Application.platform != RuntimePlatform.Android || Application.identifier != AndroidPackage ||
                driver.IsAccount || driver.IsDisposableGuest || driver.Session.Engine.State.HasPremium ||
                RedesignSessionHost.Instance?.IsFixture == true) return null;
            var asset = Resources.Load<TextAsset>(ConfigResource);
            if (!asset) return null;
            try
            {
                var config = JsonUtility.FromJson<BillingConfig>(asset.text);
                return string.IsNullOrWhiteSpace(config?.endpoint) ? null : new DeviceKajuPurchases(driver, config.endpoint);
            }
            catch (ArgumentException) { return null; }
        }

        DeviceKajuPurchases(RedesignRuntimeDriver driver, string endpoint)
        {
            this.driver = driver;
            session = driver.Session;
            var connection = new FirebasePremiumConnection(endpoint, Identity, () => auth?.CurrentUser,
                () => FirebaseAppCheck.GetInstance(app), guest: true);
            transport = new PremiumHttpTransport(connection, JsonUtility.ToJson, JsonUtility.FromJson);
            store = new UnityKajuPurchasing(session.Engine.Data, this, Identity);
            store.Changed += StoreChanged;
        }

        PremiumIdentity Identity()
        {
            if (!Current) return null;
            var user = auth?.CurrentUser;
            if (user?.IsAnonymous != true || session.Engine.State.deviceKajuWallet?.BelongsTo(user.UserId, installId) != true)
                return null;
            return new PremiumIdentity(user.UserId, session.Engine.SessionKey);
        }

        internal async Task OpenAsync()
        {
            if (!CanSave || opening || working || store.Busy) return;
            opening = true;
            try
            {
                status = null;
                if (session.Engine.State.deviceKajuWallet?.IsBound == true)
                {
                    if (Identity() == null) await EnsureIdentityAsync(create: false);
                    var owner = Identity();
                    if (CanSave && owner != null) await ReconcileWalletAsync(owner);
                }
            }
            catch (Exception) { status = "KK could not be checked. Reopen Shop to retry."; }
            finally { opening = false; StoreChanged(); }
            // Fetch unfinished orders even if the first wallet request failed. Verification still gates payment.
            if (CanSave) await store.InitializeAsync();
        }

        internal async Task BuyAsync(string sku, Func<bool> stillReviewing)
        {
            if (!CanReview(sku) || !stillReviewing()) return;
            working = true;
            status = "Preparing secure checkout…";
            StoreChanged();
            try
            {
                await EnsureIdentityAsync(create: true);
                var owner = Identity();
                if (!CanSave || owner == null || !stillReviewing()) { status = null; return; }
                // Check the deployed authority before opening a payment dialog.
                await ReconcileWalletAsync(owner);
                status = null;
                if (CanSave && stillReviewing() && !store.Purchase(sku))
                    _ = store.RestoreAsync();
            }
            catch (Exception) { status = "Checkout is unavailable. Reopen Shop to retry."; }
            finally { working = false; StoreChanged(); }
        }

        async Task EnsureIdentityAsync(bool create)
        {
            installId = DeviceKajuInstall.ReadOrCreate();
            if (auth == null)
            {
                FirebaseAppCheck.SetAppCheckProviderFactory(PlayIntegrityProviderFactory.Instance);
                if (await FirebaseApp.CheckAndFixDependenciesAsync() != DependencyStatus.Available || !Current)
                    throw new PremiumServiceException("authentication-required");
                app = FirebaseApp.GetInstance(FirebaseAppName) ?? FirebaseApp.Create(FirebaseApp.DefaultInstance.Options, FirebaseAppName);
                auth = FirebaseAuth.GetAuth(app);
            }

            var saved = session.Engine.State.deviceKajuWallet;
            var installedUid = DeviceKajuInstall.ReadUid();
            var user = auth.CurrentUser;
            if (saved?.IsBound == true)
            {
                if (user?.IsAnonymous != true || user.UserId != installedUid || !saved.BelongsTo(user.UserId, installId))
                    throw new PremiumServiceException("ownership-lost");
                return;
            }
            if (!create || !CanSave) return;
            // A restored Firebase token or an unrelated local profile must not reclaim a paid wallet.
            if (user != null) auth.SignOut();
            user = (await auth.SignInAnonymouslyAsync()).User;
            if (user?.IsAnonymous != true || !CanSave) throw new PremiumServiceException("authentication-required");
            DeviceKajuInstall.SaveUid(user.UserId);
            if (!driver.Command(e => e.BindDeviceKajuWallet(user.UserId, installId)))
                throw new PremiumServiceException("ownership-lost");
        }

        public async Task<VerifiedPackGrant> VerifyAndGrantAsync(PremiumIdentity owner, string sku, string token)
        {
            RequireOwner(owner);
            var grant = await transport.FulfillGuestAsync(owner, sku, token);
            RequireOwner(owner);
            if (grant.fulfilled && grant.uid == owner.Uid && grant.productId == sku && grant.revision.Valid &&
                grant.revision.CompareTo(minimumRevision) > 0) minimumRevision = grant.revision;
            if (grant.revoked)
            {
                await ReconcileWalletAsync(owner);
                throw new PremiumServiceException("purchase-invalid");
            }
            return grant;
        }

        public async Task ReconcileWalletAsync(PremiumIdentity owner)
        {
            RequireOwner(owner);
            var snapshot = await transport.GuestWalletAsync(owner);
            // Play's completion may arrive before Unity resumes gameplay from checkout.
            var deadline = Time.realtimeSinceStartupAsDouble + 15;
            while (Current && !driver.PresentationForeground && Time.realtimeSinceStartupAsDouble < deadline)
                await Task.Delay(100);
            RequireOwner(owner);
            if (!CanSave || !driver.Command(e => e.ApplyDeviceKajuSnapshot(owner.Uid, installId, snapshot, minimumRevision)))
                throw new PremiumServiceException("wallet-reconciliation-failed");
        }

        void RequireOwner(PremiumIdentity owner)
        {
            if (owner == null || !owner.Same(Identity())) throw new PremiumServiceException("ownership-lost");
        }

        void StoreChanged() { if (!disposed) Changed?.Invoke(); }
        public void Dispose()
        {
            disposed = true;
            store.Changed -= StoreChanged;
            store.Dispose();
        }
    }

    internal static class DeviceKajuInstall
    {
        static string FilePath(string name)
        {
            try
            {
                using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = unity.GetStatic<AndroidJavaObject>("currentActivity");
                using var directory = activity?.Call<AndroidJavaObject>("getNoBackupFilesDir");
                var path = directory?.Call<string>("getAbsolutePath");
                if (string.IsNullOrEmpty(path)) throw new IOException("The Android installation marker directory is unavailable");
                return Path.Combine(path, name);
            }
            catch (AndroidJavaException error) { throw new IOException("The Android installation marker directory is unavailable", error); }
        }

        internal static string ReadOrCreate()
        {
            string path = FilePath("rocket-raja-kk-install");
            if (File.Exists(path))
            {
                string value = File.ReadAllText(path);
                if (!PremiumWalletProtocol.OperationId(value)) throw new InvalidDataException("Invalid KK installation marker");
                return value;
            }
            string id = Guid.NewGuid().ToString("N");
            WriteMarker(path, id);
            return id;
        }

        internal static string ReadUid()
        {
            string path = FilePath("rocket-raja-kk-owner");
            return File.Exists(path) ? File.ReadAllText(path) : null;
        }

        internal static void SaveUid(string uid)
            => WriteMarker(FilePath("rocket-raja-kk-owner"), uid);

        static void WriteMarker(string path, string value)
        {
            string temporary = path + ".tmp";
            var bytes = System.Text.Encoding.UTF8.GetBytes(value);
            using (var file = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                file.Write(bytes, 0, bytes.Length);
                file.Flush(true);
            }
            if (File.Exists(path)) File.Replace(temporary, path, null);
            else File.Move(temporary, path);
        }
    }
}
