using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Masterly.Extensions.Core.Internal;

/// <summary>
/// Renders a tree with box-drawing branches, like the <c>tree</c> command. Uses an explicit stack,
/// so deep trees cannot overflow the call stack; a depth limit stops cycles.
/// </summary>
internal static class TreeRenderer
{
    private const int MaxDepth = 1000;
    private const string Branch = "├── ";
    private const string LastBranch = "└── ";
    private const string Pipe = "│   ";
    private const string Gap = "    ";

    public static string Render<T>(
        IEnumerable<T> roots,
        Func<T, IEnumerable<T>?> childrenSelector,
        Func<T, string?> labelSelector)
    {
        StringBuilder text = new StringBuilder();
        Stack<Line<T>> pending = new Stack<Line<T>>();

        foreach (T root in roots.Reverse())
        {
            pending.Push(new Line<T>(root, string.Empty, isLast: true, isRoot: true, depth: 0));
        }

        while (pending.Count > 0)
        {
            Line<T> line = pending.Pop();
            AppendLine(text, line, labelSelector(line.Node));
            PushChildren(pending, line, childrenSelector(line.Node));
        }

        // Drop only the final line break, so a label ending in spaces keeps them.
        if (text.Length >= Environment.NewLine.Length)
        {
            text.Length -= Environment.NewLine.Length;
        }

        return text.ToString();
    }

    private static void AppendLine<T>(StringBuilder text, Line<T> line, string? label)
    {
        string connector = line.IsRoot ? string.Empty : line.IsLast ? LastBranch : Branch;
        text.Append(line.Indent).Append(connector).Append(label).Append(Environment.NewLine);
    }

    private static void PushChildren<T>(Stack<Line<T>> pending, Line<T> parent, IEnumerable<T>? children)
    {
        List<T> childList = children?.ToList() ?? new List<T>();
        if (childList.Count > 0 && parent.Depth >= MaxDepth)
        {
            throw new InvalidOperationException(
                $"The tree is deeper than {MaxDepth} levels; it probably contains a cycle.");
        }

        string childIndent = parent.IsRoot ? parent.Indent : $"{parent.Indent}{(parent.IsLast ? Gap : Pipe)}";
        for (int i = childList.Count - 1; i >= 0; i--)
        {
            bool isLast = i == childList.Count - 1;
            pending.Push(new Line<T>(childList[i], childIndent, isLast, isRoot: false, parent.Depth + 1));
        }
    }

    private readonly struct Line<T>
    {
        public Line(T node, string indent, bool isLast, bool isRoot, int depth)
        {
            Node = node;
            Indent = indent;
            IsLast = isLast;
            IsRoot = isRoot;
            Depth = depth;
        }

        public T Node { get; }

        public string Indent { get; }

        public bool IsLast { get; }

        public bool IsRoot { get; }

        public int Depth { get; }
    }
}
