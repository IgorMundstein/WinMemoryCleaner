// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace WinMemoryCleaner
{
    /// <summary>The version of a WMC release: X.Y.Z if it is stable, or X.Y.Z-beta.N.</summary>
    internal sealed class ReleaseVersion : IComparable<ReleaseVersion>
    {
        private readonly int? _beta;

        private ReleaseVersion(Version version, int? beta)
        {
            _beta = beta;
            Version = version;
        }

        public bool IsBeta
        {
            get { return _beta != null; }
        }

        /// <summary>Gets the assembly version, X.Y.Z.0. All betas of a version share it with the stable release.</summary>
        public Version Version { get; private set; }

        /// <summary>Orders by version, then by beta number. The stable release comes after its betas.</summary>
        public int CompareTo(ReleaseVersion other)
        {
            if (other == null)
            {
                return 1;
            }

            var result = Version.CompareTo(other.Version);

            return result != 0 ? result : (_beta ?? int.MaxValue).CompareTo(other._beta ?? int.MaxValue);
        }

        /// <summary>Returns the tag of the release on GitHub.</summary>
        public override string ToString()
        {
            var tag = string.Format(CultureInfo.InvariantCulture, Constants.App.VersionFormat, Version.Major, Version.Minor, Version.Build);

            return IsBeta ? string.Format(CultureInfo.InvariantCulture, "{0}-beta.{1}", tag, _beta) : tag;
        }

        /// <summary>Reads a tag or a product version. The product version of a stable build has a fourth part, which is always 0.</summary>
        public static bool TryParse(string text, out ReleaseVersion release)
        {
            release = null;

            var match = Regex.Match(text ?? string.Empty, @"\A([0-9]{1,5}\.[0-9]{1,5}\.[0-9]{1,5})(?:\.0|-beta\.([0-9]{1,5}))?\z");

            if (!match.Success)
            {
                return false;
            }

            var beta = match.Groups[2];

            release = new ReleaseVersion(new Version(match.Groups[1].Value + ".0"), beta.Success ? int.Parse(beta.Value, CultureInfo.InvariantCulture) : (int?)null);

            return true;
        }
    }
}
