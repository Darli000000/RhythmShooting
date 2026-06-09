using UnityEngine;

namespace UnityServiceLocator
{
    // 同一 GameObject 上只能挂一个 Bootstrapper，避免重复初始化
    [DisallowMultipleComponent]
    // 强制要求节点上必须有 ServiceLocator 组件，否则无法工作
    [RequireComponent(typeof(ServiceLocator))]
    public abstract class Bootstrapper : MonoBehaviour
    {
        // 缓存指向所在 GameObject 的 ServiceLocator 引用
        ServiceLocator container;

        // 惰性获取：优先用缓存，没有就当场 GetComponent，避免多次查找
        internal ServiceLocator Container => container.OrNull() ?? (container = GetComponent<ServiceLocator>());

        // 标志位：确保整个生命周期里 Bootstrap() 只执行一次
        bool hasBeenBootstrapped;

        // 脚本唤醒时自动启动注册流程（保证在其它脚本 Start 前完成）
        void Awake() => BootstrapOnDemand();

        // 外部也可手动调用，但内部会保证只真正执行一次
        public void BootstrapOnDemand()
        {
            if (hasBeenBootstrapped) return; // 已经初始化过，直接跳过
            hasBeenBootstrapped = true;      // 设置标志位，防止重入
            Bootstrap();                     // 调用子类具体实现，完成服务注册
        }

        // 子类实现：在这里写具体的 Register<T>(...) 注册逻辑
        protected abstract void Bootstrap();
    }
}