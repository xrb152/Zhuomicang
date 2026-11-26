// Unity IAP / Unity Services 兼容占位实现
// 让原工程的 IAPManager 与 ShopProductIAPConfig 无需修改即可编译；
// 编辑器内使用 FakeStore：初始化即成功、购买走成功回调，方便调试商店流程。
// 不包含真实支付能力（本工程目标是单机试玩/小游戏，内购非必需）。
#if !UNITY_IAP_PRESENT
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine.Purchasing.Extension;

namespace UnityEngine.Purchasing
{
    public enum ProductType { Consumable, NonConsumable, Subscription }

    public enum PurchaseProcessingResult { Complete, Pending }

    public enum PurchaseFailureReason
    {
        Unknown, PurchasingUnavailable, ExistingPurchasePending, ProductUnavailable,
        SignatureInvalid, PaymentDeclined, DuplicateTransaction, UserCancelled
    }

    public enum InitializationFailureReason
    {
        PurchasingUnavailable, NoProductsAvailable, AppNotKnown, Unknown
    }

    public enum FakeStoreUIMode { Default, StandardClient, DeveloperConsole }

    public sealed class PurchaseFailureDescription
    {
        public string productId;
        public PurchaseFailureReason reason;
        public string message;
        public PurchaseFailureDescription() { message = string.Empty; }
        public override string ToString() { return message + " (" + reason + ")"; }
    }

    public sealed class ProductDefinition
    {
        public string id = string.Empty;
        public string storeSpecificId = string.Empty;
        public ProductType type = ProductType.Consumable;
    }

    public sealed class ProductMetadata
    {
        public string localizedTitle = string.Empty;
        public string localizedDescription = string.Empty;
        public string localizedPriceString = "$0.99";
        public string isoCurrencyCode = "USD";
    }

    public sealed class Product
    {
        public ProductDefinition definition = new ProductDefinition();
        public ProductMetadata metadata = new ProductMetadata();
        public bool availableToPurchase = true;

        internal Product(string id, ProductType type)
        {
            definition.id = id;
            definition.storeSpecificId = id;
            definition.type = type;
            metadata.localizedTitle = id;
        }
    }

    public sealed class ProductCollection
    {
        private readonly Dictionary<string, Product> _map;

        internal ProductCollection(Dictionary<string, Product> map)
        {
            _map = map;
        }

        public Product WithID(string id)
        {
            Product p;
            if (_map != null && _map.TryGetValue(id, out p)) return p;
            // 未知 id 也返回一个占位 Product，避免 GetTitle 处空引用
            return new Product(id, ProductType.Consumable);
        }

        public IEnumerable<Product> all
        {
            get { return _map != null ? (IEnumerable<Product>)_map.Values : new Product[0]; }
        }
    }

    public sealed class PurchaseEventArgs : EventArgs
    {
        public Product purchasedProduct { get; internal set; }
    }

    public interface IStoreController
    {
        ProductCollection products { get; }
        void InitiatePurchase(Product product);
    }

    public interface IExtensionProvider
    {
        T GetExtension<T>() where T : class;
    }

    public interface IStoreListener
    {
        void OnInitialized(IStoreController controller, IExtensionProvider extensions);
        void OnPurchaseFailed(Product product, PurchaseFailureReason failureReason);
        void OnInitializeFailed(InitializationFailureReason error);
        PurchaseProcessingResult ProcessPurchase(PurchaseEventArgs args);
    }

    public interface IDetailedStoreListener : IStoreListener
    {
        void OnPurchaseFailed(Product product, PurchaseFailureDescription failureDescription);
        void OnInitializeFailed(InitializationFailureReason error, string message);
    }

    public interface IStoreModule { }

    public sealed class StandardPurchasingModule : IStoreModule
    {
        private static readonly StandardPurchasingModule _instance = new StandardPurchasingModule();
        public bool useFakeStoreAlways = true;
        public FakeStoreUIMode useFakeStoreUIMode = FakeStoreUIMode.Default;

        public static StandardPurchasingModule Instance() { return _instance; }
    }

    public sealed class ConfigurationBuilder
    {
        internal readonly Dictionary<string, Product> Products = new Dictionary<string, Product>();

        public static ConfigurationBuilder Instance(IStoreModule module)
        {
            return new ConfigurationBuilder();
        }

        public void AddProduct(string id, ProductType type)
        {
            Products[id] = new Product(id, type);
        }
    }

    internal sealed class FakeStoreController : IStoreController
    {
        private readonly ProductCollection _products;
        private IDetailedStoreListener _listener;

        internal FakeStoreController(Dictionary<string, Product> products)
        {
            _products = new ProductCollection(products);
        }

        internal void BindListener(IDetailedStoreListener listener) { _listener = listener; }

        public ProductCollection products { get { return _products; } }

        public void InitiatePurchase(Product product)
        {
            if (_listener == null || product == null) return;
            var args = new PurchaseEventArgs { purchasedProduct = product };
            _listener.ProcessPurchase(args);
        }
    }

    internal sealed class FakeExtensionProvider : IExtensionProvider
    {
        private readonly Dictionary<Type, object> _map = new Dictionary<Type, object>();

        internal void Register<T>(T value) where T : class { _map[typeof(T)] = value; }

        public T GetExtension<T>() where T : class
        {
            object value;
            if (_map.TryGetValue(typeof(T), out value)) return value as T;
            return null;
        }
    }

    public static class UnityPurchasing
    {
        public static void Initialize(IStoreListener listener, ConfigurationBuilder builder)
        {
            if (listener == null) return;

            var controller = new FakeStoreController(builder != null ? builder.Products : new Dictionary<string, Product>());
            var extensions = new FakeExtensionProvider();
            var apple = new FakeAppleExtensions();
            extensions.Register<IAppleExtensions>(apple);

            IDetailedStoreListener detailed = listener as IDetailedStoreListener;
            if (detailed != null) controller.BindListener(detailed);

            // 对应真实 SDK 的异步初始化成功回调（编辑器下即时完成）
            listener.OnInitialized(controller, extensions);
        }
    }
}

namespace UnityEngine.Purchasing.Extension
{
    public interface IAppleExtensions
    {
        void RestoreTransactions(Action<bool, string> callback);
    }

    internal sealed class FakeAppleExtensions : IAppleExtensions
    {
        public void RestoreTransactions(Action<bool, string> callback)
        {
            if (callback != null) callback(true, string.Empty);
        }
    }
}

namespace Unity.Services.Core.Environments
{
    // IAPManager 引用了该命名空间；占位类保证 using 有效
    internal sealed class EnvironmentPlaceholder { }
}

namespace Unity.Services.Core
{
    public sealed class InitializationOptions
    {
        private string _environment;
        public InitializationOptions SetEnvironmentName(string environment)
        {
            _environment = environment;
            return this;
        }
        public string EnvironmentName { get { return _environment; } }
    }

    public static class UnityServices
    {
        public static Task InitializeAsync(InitializationOptions options)
        {
            return Task.CompletedTask;
        }
    }
}
#endif
