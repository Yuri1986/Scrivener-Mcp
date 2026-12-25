using System.Text;

using Scrivener.Core.Rtf.Models;
using Scrivener.Tests.Common.Composition.Services;

namespace Scrivener.Tests.Unit.Rtf;

public abstract class RtfReadingTestBase
{
    protected const string Header = @"{\rtf1\ansi\ansicpg1252\uc1\deff0{\fonttbl{\f0\fcharset238 A;}{\f1\fcharset0 B;}}{\colortbl;\red0\green0\blue0;}";

    protected static RtfDocument Parse(string body) => TestParts.Rtf.Read(Encoding.Latin1.GetBytes(Header + body + "}"));
}