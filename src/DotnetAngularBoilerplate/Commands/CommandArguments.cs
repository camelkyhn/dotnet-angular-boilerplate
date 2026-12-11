using System;
using System.Collections.Generic;

namespace DotnetAngularBoilerplate.Commands
{
    public sealed class CommandArguments
    {
        private readonly Dictionary<string, List<string>> _optionDictionary = new(StringComparer.Ordinal);
        private readonly HashSet<string> _flagSet = new(StringComparer.Ordinal);

        private CommandArguments()
        {
        }

        public List<string> PositionalList { get; } = [];

        public static CommandArguments Parse(IReadOnlyList<string> argumentList, ISet<string> flagNames, IReadOnlyDictionary<string, string> aliasDictionary)
        {
            var arguments = new CommandArguments();
            for (var index = 0; index < argumentList.Count; index++)
            {
                var argument = argumentList[index];
                if (!argument.StartsWith('-'))
                {
                    arguments.PositionalList.Add(argument);
                    continue;
                }

                var name = aliasDictionary.TryGetValue(argument, out var alias) ? alias : argument;
                if (flagNames.Contains(name))
                {
                    arguments._flagSet.Add(name);
                    continue;
                }

                if (index + 1 >= argumentList.Count)
                {
                    throw new CommandException($"The '{argument}' option needs a value.");
                }

                if (!arguments._optionDictionary.TryGetValue(name, out var valueList))
                {
                    valueList = [];
                    arguments._optionDictionary[name] = valueList;
                }

                valueList.Add(argumentList[++index]);
            }

            return arguments;
        }

        public string GetOption(string name)
        {
            return _optionDictionary.TryGetValue(name, out var valueList) ? valueList[^1] : null;
        }

        public IReadOnlyList<string> GetOptionList(string name)
        {
            return _optionDictionary.TryGetValue(name, out var valueList) ? valueList : [];
        }

        public bool HasFlag(string name)
        {
            return _flagSet.Contains(name);
        }

        public void EnsureOnly(IEnumerable<string> optionNames)
        {
            var allowed = new HashSet<string>(optionNames, StringComparer.Ordinal);
            foreach (var name in _optionDictionary.Keys)
            {
                if (!allowed.Contains(name))
                {
                    throw new CommandException($"Unknown option '{name}'.");
                }
            }
        }
    }
}