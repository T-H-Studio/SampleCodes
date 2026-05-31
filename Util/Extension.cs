using System;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Reflection;
using System.Threading.Tasks;
using System.Threading;

public static class Extension
{
    /// <summary>
    /// リストを高パフォーマンスでシャッフルする拡張メソッド
    /// </summary>
    public static IEnumerable<T> Shuffle<T>(this IEnumerable<T> source)
    {
        var list = source.ToList();

        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);

            (list[j], list[i]) = (list[i], list[j]);
        }

        return list;
    }
}