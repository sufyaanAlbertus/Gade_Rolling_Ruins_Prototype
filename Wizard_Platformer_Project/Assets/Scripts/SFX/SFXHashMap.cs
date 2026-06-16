using System;
using NUnit.Framework;
using UnityEngine;
using static UnityEditor.Experimental.GraphView.Port;

namespace Assets.Scripts.SFX
{

    public class SFXHashMap
    {

        //fields
        private Entry[] _buckets;
        private int _capacity;
        private int _count;

        public int Count => _count;
        public bool IsEmpty => _count == 0;

        //linked list node
        private class Entry
        {
            public string Key;
            public AudioClip Value;
            public Entry Next;  

            
            public Entry(string key, AudioClip value)
            {
                Key = key;
                Value = value;
                Next = null;
            }


        }

        //constructor
        public SFXHashMap(int capacity = 31)
        {
            _capacity = capacity;
            _buckets = new Entry[_capacity];
            _count = 0;
        }

        //hash function
        private int Hash(string key)
        {
            if (string.IsNullOrEmpty(key)) return 0;

            int hash = 5381;
            foreach (char c in key)
                hash = ((hash << 5) + hash) ^ c;

            return Math.Abs(hash) % _capacity;
        }


        //put method
        public void Put(string key, AudioClip clip)
        {
            if (string.IsNullOrEmpty(key)) return;

            int index = Hash(key);
            Entry current = _buckets[index];

            while (current != null)
            {
                if (current.Key == key)
                {
                    current.Value = clip;
                    return;
                }
                current = current.Next;
            }

            Entry newEntry = new Entry(key, clip);
            newEntry.Next = _buckets[index];
            _buckets[index] = newEntry;
            _count++;
        }

        //get method
        public AudioClip Get(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;

            int index = Hash(key);
            Entry current = _buckets[index];

            while (current != null)
            {
                if (current.Key == key)
                    return current.Value;
                current = current.Next;
            }

            Debug.LogWarning($"[SFXHashMap] Key '{key}' not found.");
            return null;
        }

        //contains key method
        public bool ContainsKey(string key)
        {
            if (string.IsNullOrEmpty(key)) return false;

            int index = Hash(key);
            Entry current = _buckets[index];

            while (current != null)
            {
                if (current.Key == key) return true;
                current = current.Next;
            }
            return false;
        }

        //remove method
        public bool Remove(string key)
        {
            if (string.IsNullOrEmpty(key)) return false;

            int index = Hash(key);
            Entry current = _buckets[index];
            Entry prev = null;

            while (current != null)
            {
                if (current.Key == key)
                {
                    if (prev == null)
                        _buckets[index] = current.Next;
                    else
                        prev.Next = current.Next;

                    _count--;
                    return true;
                }
                prev = current;
                current = current.Next;
            }
            return false;
        }

        //clear method
        public void Clear()
        {
            for (int i = 0; i < _capacity; i++)
                _buckets[i] = null;
            _count = 0;
        }

        public void PrintAll()
        {
            Debug.Log($"[SFXHashMap] {_count} entries across {_capacity} buckets:");
            for (int i = 0; i < _capacity; i++)
            {
                Entry current = _buckets[i];
                while (current != null)
                {
                    Debug.Log($"  bucket[{i}] key='{current.Key}' " +
                              $"clip={current.Value?.name ?? "null"}");
                    current = current.Next;
                }
            }
        }

    }

}



