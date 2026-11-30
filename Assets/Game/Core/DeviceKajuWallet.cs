using System;
using System.Linq;
using System.Numerics;

namespace RocketRaja.Core
{
    [Serializable]
    public sealed class DeviceKajuWallet
    {
        public const int SaveSchema = 4;
        public string uid, installId;
        public Natural revision, grants, revoked, remaining, refundDebt;

        public bool IsBound => !string.IsNullOrEmpty(uid);
        public bool IsUnbound => !IsBound && string.IsNullOrEmpty(installId) &&
            ZeroOrMissing(revision) && ZeroOrMissing(grants) && ZeroOrMissing(revoked) &&
            ZeroOrMissing(remaining) && ZeroOrMissing(refundDebt);
        static bool ZeroOrMissing(Natural value) => string.IsNullOrEmpty(value.digits) || value.digits == "0";
        internal static bool ValidUid(string value) => value != null && value.Length > 0 && value.Length <= 128 &&
            value.All(c => c >= 'A' && c <= 'Z' || c >= 'a' && c <= 'z' || c >= '0' && c <= '9' || c == '-' || c == '_');

        public bool BelongsTo(string owner, string install) => IsBound && uid == owner && installId == install;
        public DeviceKajuWallet Copy() => (DeviceKajuWallet)MemberwiseClone();
        public bool Valid(Natural balance) => ValidUid(uid) && PremiumWalletProtocol.OperationId(installId) &&
            revision.Valid && grants.Valid && revoked.Valid && revoked.CompareTo(grants) <= 0 && remaining.Valid &&
            refundDebt.Valid && (remaining.IsZero || refundDebt.IsZero) && remaining.CompareTo(balance) <= 0 &&
            remaining.Value <= grants.Value - revoked.Value && refundDebt.CompareTo(revoked) <= 0;
    }

    [Serializable]
    public sealed class DeviceKajuSnapshot
    {
        public string uid, revision, grants, revoked;
    }

    public sealed partial class RedesignEngine
    {
        public bool BindDeviceKajuWallet(string uid, string installId)
        {
            if (!MutationAllowed() || State.HasPremium || State.HasDevelopmentShop || State.developmentFixture ||
                State.requiresDrawReconciliation || !string.IsNullOrEmpty(State.migrationSourceDigest) ||
                !DeviceKajuWallet.ValidUid(uid) || !PremiumWalletProtocol.OperationId(installId)) return false;
            if (State.deviceKajuWallet?.IsBound == true) return State.deviceKajuWallet.BelongsTo(uid, installId);
            return Commit(s => {
                s.schema = DeviceKajuWallet.SaveSchema;
                s.deviceKajuWallet = new DeviceKajuWallet {
                    uid = uid, installId = installId, revision = 0, grants = 0, revoked = 0, remaining = 0, refundDebt = 0
                };
                return true;
            });
        }

        public bool DiscardCopiedDeviceKajuWallet(string installId)
        {
            var wallet = State.deviceKajuWallet;
            if (!MutationAllowed() || !PremiumWalletProtocol.OperationId(installId)) return false;
            if (wallet?.IsBound != true || wallet.installId == installId) return true;
            return Commit(s => { s.kajuKatli -= wallet.remaining; s.deviceKajuWallet = null; return true; });
        }

        public bool ApplyDeviceKajuSnapshot(string uid, string installId, DeviceKajuSnapshot snapshot, Natural minimumRevision)
        {
            var wallet = State.deviceKajuWallet;
            if (!MutationAllowed() || State.requiresDrawReconciliation || wallet?.BelongsTo(uid, installId) != true ||
                snapshot == null || snapshot.uid != uid || !minimumRevision.Valid) return false;
            var revision = new Natural { digits = snapshot.revision };
            var grants = new Natural { digits = snapshot.grants };
            var revoked = new Natural { digits = snapshot.revoked };
            if (!revision.Valid || !grants.Valid || !revoked.Valid || revoked.CompareTo(grants) > 0 ||
                revision.CompareTo(minimumRevision) < 0 || revision.CompareTo(wallet.revision) < 0 ||
                grants.CompareTo(wallet.grants) < 0 || revoked.CompareTo(wallet.revoked) < 0) return false;
            if (revision.CompareTo(wallet.revision) == 0)
                return grants.digits == wallet.grants.digits && revoked.digits == wallet.revoked.digits;

            return Commit(s => {
                var next = s.deviceKajuWallet;
                var paid = next.remaining.Value + (grants.Value - next.grants.Value) -
                    (revoked.Value - next.revoked.Value) - next.refundDebt.Value;
                var remaining = new Natural(BigInteger.Max(BigInteger.Zero, paid));
                s.kajuKatli = s.kajuKatli - next.remaining + remaining;
                next.remaining = remaining;
                next.refundDebt = new Natural(BigInteger.Max(BigInteger.Zero, -paid));
                next.revision = revision;
                next.grants = grants;
                next.revoked = revoked;
                return true;
            });
        }

        static void SpendKajuKatli(RedesignState state, int cost)
        {
            state.kajuKatli -= (Natural)cost;
            var wallet = state.deviceKajuWallet;
            if (wallet?.IsBound == true && wallet.remaining.CompareTo(state.kajuKatli) > 0)
                wallet.remaining = state.kajuKatli;
        }
    }
}
