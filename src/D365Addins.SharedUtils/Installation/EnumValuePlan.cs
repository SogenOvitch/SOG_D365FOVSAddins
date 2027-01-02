using Microsoft.Dynamics.AX.Metadata.Core.Collections;
using Microsoft.Dynamics.AX.Metadata.MetaModel;

using System;
using System.Collections.Generic;
using System.Linq;

namespace D365Addins.SharedUtils
{
    /// <summary>
    /// The values an enum, or an enum extension, is to have, in order. A value that is there keeps its other
    /// properties; one that is there but that the user was not shown is kept, after the others.
    /// </summary>
    internal sealed class EnumValuePlan
    {
        private readonly List<EnumValueSpec> values;
        private readonly HashSet<string> removed;
        private readonly bool isNumbered;

        /// <param name="removed">The names of the values to take out.</param>
        /// <param name="isNumbered">Whether values have an integer: those of an extension have none.</param>
        public EnumValuePlan(IEnumerable<EnumValueSpec> values, IEnumerable<string> removed, bool isNumbered)
        {
            this.values = values.ToList();
            this.removed = new HashSet<string>(removed, StringComparer.OrdinalIgnoreCase);
            this.isNumbered = isNumbered;
        }

        /// <summary>Whether the values are already as planned.</summary>
        public bool IsDone(KeyedObjectCollection<AxEnumValue> existing)
        {
            var entries = EntriesFor(existing);
            return entries.Count == existing.Count && entries.Zip(existing, (entry, value) =>
                entry.Source == value && value.Name == entry.Name && value.Value == entry.Value &&
                (value.Label ?? string.Empty) == (entry.Label ?? string.Empty)).All(same => same);
        }

        public void Apply(KeyedObjectCollection<AxEnumValue> target)
        {
            var entries = EntriesFor(target);

            target.Clear(); // first: it is keyed by name
            foreach (Entry entry in entries)
            {
                AxEnumValue value = entry.Source ?? new AxEnumValue();
                value.Name = entry.Name;
                value.Label = entry.Label;
                value.Value = entry.Value;
                target.Add(value);
            }
        }

        private List<Entry> EntriesFor(KeyedObjectCollection<AxEnumValue> existing)
        {
            var left = existing.ToList();
            int next = left.Select(x => x.Value + 1).Concat(values.Select(x => (x.Value ?? -1) + 1)).DefaultIfEmpty(0).Max();
            var entries = new List<Entry>();

            foreach (EnumValueSpec spec in values)
            {
                // By its name too: after a first generation, it has the new one.
                AxEnumValue source = Find(left, spec.PreviousName) ?? Find(left, spec.Name);
                left.Remove(source);

                entries.Add(new Entry
                {
                    Source = source,
                    Name = spec.Name,
                    Label = spec.Label,
                    Value = !isNumbered ? source?.Value ?? 0 : spec.Value ?? source?.Value ?? next++,
                });
            }

            entries.AddRange(left.Where(x => !removed.Contains(x.Name))
                .Select(x => new Entry { Source = x, Name = x.Name, Label = x.Label, Value = x.Value }));
            return entries;
        }

        private static AxEnumValue Find(IEnumerable<AxEnumValue> values, string name)
        {
            return values.FirstOrDefault(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase));
        }

        private sealed class Entry
        {
            public AxEnumValue Source;
            public string Name;
            public string Label;
            public int Value;
        }
    }
}
