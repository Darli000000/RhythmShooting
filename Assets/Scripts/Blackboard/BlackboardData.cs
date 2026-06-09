using System;
using System.Collections.Generic;
using UnityEngine;

namespace BlackboardSystem {

    /// <summary>
    /// 一个作为黑板数据容器或“模板”的 ScriptableObject。
    /// 它允许设计师将黑板的默认值集合作为一种项目资源进行保存和管理。
    /// 例如，你可以为“小兵AI”和“BossAI”分别创建不同的 BlackboardData 资产，它们各自拥有不同的初始值。
    /// </summary>
    // 这个特性使得我们可以直接从Unity编辑器的 "Assets/Create" 菜单中创建此类的实例。
    // 在unity编辑器中创建实例然后在BlackboardController激活时直接将所有Data写入Blackboard
    [CreateAssetMenu(fileName = "New Blackboard Data", menuName = "Blackboard/Blackboard Data")]
    public class BlackboardData : ScriptableObject {
        public List<BlackboardEntryData> entries = new();

        public void SetValuesOnBlackboard(Blackboard blackboard) {
            foreach (var entry in entries) {
                entry.SetValueOnBlackboard(blackboard);
            }
        }
    }


    /// <summary>
    /// 代表 BlackboardData 资产中的一条可被序列化的键值对数据。
    /// 它将键存储为易于编辑的字符串，将值存储在特制的 AnyValue 结构体中，以便在Inspector中进行配置。
    /// </summary>
    [Serializable]
    public class BlackboardEntryData : ISerializationCallbackReceiver {
        public string keyName;
        public AnyValue.ValueType valueType;
        public AnyValue value;

        /// <summary>
        /// 将此条目中定义的数据应用到指定的运行时 Blackboard 上。
        /// </summary>
        /// <param name="blackboard">目标 Blackboard 实例。</param>
        public void SetValueOnBlackboard(Blackboard blackboard) {
            // 步骤1: 将字符串类型的 keyName 转换为经过哈希计算的、高效的 BlackboardKey。
            var key = blackboard.GetOrRegisterKey(keyName);
            // 步骤2: 使用下面的“分派表”来根据值的类型，调用正确的 SetValue<T> 泛型方法。
            setValueDispatchTable[value.type](blackboard, key, value);
        }
        
        // 这是一个“分派表”（Dispatch Table），一种优雅且高效的设计模式，用于替代庞大的 switch 或 if-else 结构。
        // 它是一个字典，将一个枚举值（ValueType）直接映射到一个具体的操作（一个Lambda表达式/匿名函数）。
        // 这种设计使得代码极易扩展：要支持一个新类型，只需向这个字典添加一个新条目即可。
        // Dispatch table to set different types of value on the blackboard
        static Dictionary<AnyValue.ValueType, Action<Blackboard, BlackboardKey, AnyValue>> setValueDispatchTable = new() {
            { AnyValue.ValueType.Int, (blackboard, key, anyValue) => blackboard.SetValue<int>(key, anyValue) },
            { AnyValue.ValueType.Float, (blackboard, key, anyValue) => blackboard.SetValue<float>(key, anyValue) },
            { AnyValue.ValueType.Bool, (blackboard, key, anyValue) => blackboard.SetValue<bool>(key, anyValue) },
            { AnyValue.ValueType.String, (blackboard, key, anyValue) => blackboard.SetValue<string>(key, anyValue) },
            { AnyValue.ValueType.Vector3, (blackboard, key, anyValue) => blackboard.SetValue<Vector3>(key, anyValue) },
        };
        
        public void OnBeforeSerialize() { }
        public void OnAfterDeserialize() => value.type = valueType;
    }

    /// <summary>
    /// 一个特制的结构体，用于在Unity的序列化系统中存储一个“可变类型”的值（如整数、浮点数、布尔值等）。
    /// 这是一种在C#中实现“变体”或“联合体”的常见模式，使得在Inspector中编辑不同类型的值成为可能。
    /// 它的工作原理是为每种可能的类型都设置一个字段，然后用一个枚举来标记当前哪个字段是有效的。
    /// </summary>
    [Serializable]
    public struct AnyValue {
        public enum ValueType { Int, Float, Bool, String, Vector3 }
        public ValueType type;
        
        // Storage for different types of values
        public int intValue;
        public float floatValue;
        public bool boolValue;
        public string stringValue;
        public Vector3 vector3Value;
        // Add more types as needed, but remember to add them to the dispatch table above and the custom Editor
        
        // Implicit conversion operators to convert AnyValue to different types
        public static implicit operator int(AnyValue value) => value.ConvertValue<int>();
        public static implicit operator float(AnyValue value) => value.ConvertValue<float>();
        public static implicit operator bool(AnyValue value) => value.ConvertValue<bool>();
        public static implicit operator string(AnyValue value) => value.ConvertValue<string>();
        public static implicit operator Vector3(AnyValue value) => value.ConvertValue<Vector3>();

        T ConvertValue<T>() {
            return type switch {
                ValueType.Int => AsInt<T>(intValue),
                ValueType.Float => AsFloat<T>(floatValue),
                ValueType.Bool => AsBool<T>(boolValue),
                ValueType.String => (T)(object)stringValue,
                ValueType.Vector3 => AsVector3<T>(vector3Value),
                _ => throw new NotSupportedException($"Not supported value type: {typeof(T)}")
            };
        }
        
        // Helper methods for safe type conversions of the value types without the cost of boxing
        T AsBool<T>(bool value) => typeof(T) == typeof(bool) && value is T correctType ? correctType : default;
        T AsInt<T>(int value) => typeof(T) == typeof(int) && value is T correctType ? correctType : default;
        T AsFloat<T>(float value) => typeof(T) == typeof(float) && value is T correctType ? correctType : default;
        T AsVector3<T>(Vector3 value) => typeof(T) == typeof(Vector3) && value is T correctType ? correctType : default;
    }
}