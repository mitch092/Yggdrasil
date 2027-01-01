using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Yggdrasil.Baker.Emit
{
    /// <summary>
    /// Writes C# code: lines with their indentation, blocks, and the literals of the values that the Baker writes down.
    /// </summary>
    internal sealed class CodeWriter
    {
        private const string Indent = "    ";

        private readonly StringBuilder text = new();
        private int depth;

        /// <summary>
        /// A line of code at the current depth, or an empty line.
        /// </summary>
        public void Line(string line = "")
        {
            if (line.Length > 0)
            {
                for (int i = 0; i < depth; i++)
                {
                    text.Append(Indent);
                }
                text.Append(line);
            }
            text.Append('\n');
        }

        /// <summary>
        /// A line that opens a block: the line, an opening bracket on the next one, and everything after it one step deeper.
        /// </summary>
        public void Open(string line, string bracket = "{")
        {
            Line(line);
            Line(bracket);
            depth++;
        }

        /// <summary>
        /// The closing bracket of a block.
        /// </summary>
        public void Close(string bracket = "}")
        {
            depth--;
            Line(bracket);
        }

        /// <summary>
        /// Everything after this is one step deeper, until Shallower or Close.
        /// </summary>
        public void Deeper() => depth++;

        public void Shallower() => depth--;

        /// <summary>
        /// A doc comment of one or more lines.
        /// </summary>
        public void Summary(params string[] lines)
        {
            Line("/// <summary>");
            foreach (string line in lines)
            {
                Line("/// " + line);
            }
            Line("/// </summary>");
        }

        /// <summary>
        /// Values with a comma after each, a fixed number of them per line.
        /// </summary>
        public void Values(IEnumerable<string> values, int perLine)
        {
            StringBuilder line = new();
            int count = 0;
            foreach (string value in values)
            {
                if (count > 0)
                {
                    line.Append(' ');
                }
                line.Append(value).Append(',');
                if (++count == perLine)
                {
                    Line(line.ToString());
                    line.Clear();
                    count = 0;
                }
            }
            if (count > 0)
            {
                Line(line.ToString());
            }
        }

        public override string ToString() => text.ToString();

        /// <summary>
        /// A string as C# writes it, or null. Everything that could be misread by a compiler or an editor is escaped: quotes, backslashes, and characters that do not show.
        /// </summary>
        public static string Literal(string? value)
        {
            if (value == null)
            {
                return "null";
            }
            StringBuilder literal = new("\"", value.Length + 2);
            foreach (char character in value)
            {
                switch (character)
                {
                    case '\\':
                        literal.Append(@"\\");
                        break;
                    case '"':
                        literal.Append("\\\"");
                        break;
                    case '\n':
                        literal.Append(@"\n");
                        break;
                    case '\r':
                        literal.Append(@"\r");
                        break;
                    case '\t':
                        literal.Append(@"\t");
                        break;
                    default:
                        UnicodeCategory category = char.GetUnicodeCategory(character);
                        bool shows = category is not (UnicodeCategory.Control or UnicodeCategory.Format or UnicodeCategory.Surrogate or UnicodeCategory.PrivateUse
                            or UnicodeCategory.OtherNotAssigned or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator);
                        if (shows)
                        {
                            literal.Append(character);
                        }
                        else
                        {
                            literal.Append(CultureInfo.InvariantCulture, $"\\u{(int)character:X4}");
                        }
                        break;
                }
            }
            return literal.Append('"').ToString();
        }

        /// <summary>
        /// A whole number as C# writes it.
        /// </summary>
        public static string Literal(int value) => value.ToString(CultureInfo.InvariantCulture);

        /// <summary>
        /// A number as C# writes it, in the shortest form that reads back as the same number, or null.
        /// </summary>
        public static string Literal(double? value)
        {
            if (value is not double number)
            {
                return "null";
            }
            if (!double.IsFinite(number))
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, "Only a finite number can be written down.");
            }
            return number.ToString("R", CultureInfo.InvariantCulture) + "d";
        }

        public static string Literal(bool value) => value ? "true" : "false";

        /// <summary>
        /// A value of an enum as C# writes it: its type and its name. A value without a name cannot be written.
        /// </summary>
        public static string Literal<TEnum>(TEnum value)
            where TEnum : struct, Enum
        {
            string name = Enum.GetName(value) ?? throw new ArgumentOutOfRangeException(nameof(value), value, $"{typeof(TEnum).Name} has no name for this value.");
            return $"{typeof(TEnum).Name}.{name}";
        }

        /// <summary>
        /// Text for a comment that sits inside a line of code.
        /// </summary>
        public static string Comment(string text) => $"/* {text.Replace("*/", "* /", StringComparison.Ordinal)} */";
    }
}
