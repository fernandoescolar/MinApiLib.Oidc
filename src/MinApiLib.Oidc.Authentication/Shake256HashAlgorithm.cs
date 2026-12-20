// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Authentication;

/// <summary>SHAKE256 with 64 octets of output, as a <see cref="HashAlgorithm"/>.</summary>
internal sealed class Shake256HashAlgorithm : HashAlgorithm
{
    private const int OutputLength = 64;
    private readonly Shake256 _shake = new();

    public Shake256HashAlgorithm() => HashSizeValue = OutputLength * 8;

    public override void Initialize() => _shake.Reset();

    protected override void HashCore(byte[] array, int ibStart, int cbSize) => _shake.AppendData(array.AsSpan(ibStart, cbSize));

    protected override byte[] HashFinal() => _shake.GetHashAndReset(OutputLength);

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _shake.Dispose();
        }

        base.Dispose(disposing);
    }
}
