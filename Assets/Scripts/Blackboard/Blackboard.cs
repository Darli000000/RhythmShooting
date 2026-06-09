using System;
using System.Collections.Generic;

namespace BlackboardSystem {

    // 用于Blackboard的数据类型结构体，使用哈希码方便blackboard操作
    [Serializable]
    public readonly struct BlackboardKey : IEquatable<BlackboardKey> {
        readonly string name;
        readonly int hashedKey;

        public BlackboardKey(string name) {
            this.name = name;
            // 核心转换逻辑，字符串to哈希码，内部函数
            hashedKey = name.ComputeFNV1aHash();
        }
        
        public bool Equals(BlackboardKey other) => hashedKey == other.hashedKey;
        
        public override bool Equals(object obj) => obj is BlackboardKey other && Equals(other);
        public override int GetHashCode() => hashedKey;
        public override string ToString() => name;
        
        public static bool operator ==(BlackboardKey lhs, BlackboardKey rhs) => lhs.hashedKey == rhs.hashedKey;
        public static bool operator !=(BlackboardKey lhs, BlackboardKey rhs) => !(lhs == rhs);
    }

    // 用于储存blackboard中的记录，链接BlackboardKey与object的相关属性
    [Serializable]
    public class BlackboardEntry<T> {
        public BlackboardKey Key { get; }
        public T Value { get; }
        public Type ValueType { get; }

        public BlackboardEntry(BlackboardKey key, T value) {
            Key = key;
            Value = value;
            ValueType = typeof(T);
        }
        
        public override bool Equals(object obj) => obj is BlackboardEntry<T> other && other.Key == Key;
        public override int GetHashCode() => Key.GetHashCode();
    }
    
    [Serializable]
    public class Blackboard {
        Dictionary<string, BlackboardKey> keyRegistry = new();
        Dictionary<BlackboardKey, object> entries = new();
        
        public List<Action> PassedActions { get; } = new();

        public void AddAction(Action action) {
            Preconditions.CheckNotNull(action);
            PassedActions.Add(action);
        }
        
        public void ClearActions() => PassedActions.Clear();

        // 检查函数，遍历所有entries，打印entries中的key和value
        public void Debug() {
            foreach (var entry in entries) {
                // 获取条目值（这是一个 object，实际上是某个 BlackboardEntry<T>）的类型。
                var entryType = entry.Value.GetType();

                if (entryType.IsGenericType && entryType.GetGenericTypeDefinition() == typeof(BlackboardEntry<>)) {
                    // 通过反射获取名为 "Value" 的公共属性，并获取具体的值，最后log出来
                    var valueProperty = entryType.GetProperty("Value");
                    if (valueProperty == null) continue;
                    var value = valueProperty.GetValue(entry.Value);
                    UnityEngine.Debug.Log($"Key: {entry.Key}, Value: {value}");
                }
            }
        }

        // 从entries中依据key获取value
        public bool TryGetValue<T>(BlackboardKey key, out T value) {
            if (entries.TryGetValue(key, out var entry) && entry is BlackboardEntry<T> castedEntry) {
                value = castedEntry.Value;
                return true;
            }
            
            value = default;
            return false;
        }
        
        // 在entries中根据key设置条目，条目类型必须是BlackboardEntry
        public void SetValue<T>(BlackboardKey key, T value) {
            entries[key] = new BlackboardEntry<T>(key, value);
        }

        public BlackboardKey GetOrRegisterKey(string keyName) {
            // 检查keyname是否合法，非null
            Preconditions.CheckNotNull(keyName);

            // 检查若没有key，则注册新的key
            if (!keyRegistry.TryGetValue(keyName, out BlackboardKey key)) {
                key = new BlackboardKey(keyName);
                keyRegistry[keyName] = key;
            }
            
            return key;
        }
        
        public bool ContainsKey(BlackboardKey key) => entries.ContainsKey(key);
        
        public void Remove(BlackboardKey key) => entries.Remove(key);
    }
}