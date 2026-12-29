using System.Net;
using System.Net.Sockets;

namespace Orchestra.Component.HttpFoundation;

public static class IpUtils
{
    public static bool CheckIp(string requestIp, string ipOrCidr)
    {
        if (!IPAddress.TryParse(requestIp, out var clientAddr))
            return false;

        var slashIdx = ipOrCidr.IndexOf('/');
        if (slashIdx < 0)
        {
            return IPAddress.TryParse(ipOrCidr, out var singleAddr) &&
                   Normalize(clientAddr).Equals(Normalize(singleAddr));
        }

        var networkPart = ipOrCidr[..slashIdx];
        var prefixPart = ipOrCidr[(slashIdx + 1)..];

        if (!IPAddress.TryParse(networkPart, out var networkAddr) ||
            !int.TryParse(prefixPart, out var prefixLength))
        {
            return false;
        }

        clientAddr = Normalize(clientAddr);
        networkAddr = Normalize(networkAddr);

        if (clientAddr.AddressFamily != networkAddr.AddressFamily)
            return false;

        var maxBits = clientAddr.AddressFamily == AddressFamily.InterNetwork ? 32 : 128;
        if (prefixLength < 0 || prefixLength > maxBits)
            return false;

        var clientBytes = clientAddr.GetAddressBytes();
        var networkBytes = networkAddr.GetAddressBytes();

        var fullBytes = prefixLength / 8;
        var remainingBits = prefixLength % 8;

        for (var i = 0; i < fullBytes; i++)
        {
            if (clientBytes[i] != networkBytes[i])
                return false;
        }

        if (remainingBits > 0)
        {
            var mask = (byte)(0xFF << (8 - remainingBits));
            if ((clientBytes[fullBytes] & mask) != (networkBytes[fullBytes] & mask))
                return false;
        }

        return true;
    }

    public static bool CheckIp(string requestIp, IEnumerable<string> ipsOrCidrs)
        => ipsOrCidrs.Any(cidr => CheckIp(requestIp, cidr));

    public static string Anonymize(string ip)
    {
        if (!IPAddress.TryParse(ip, out var addr))
            return ip;

        addr = Normalize(addr);
        var bytes = addr.GetAddressBytes();

        if (addr.AddressFamily == AddressFamily.InterNetwork)
        {
            bytes[3] = 0;
            return new IPAddress(bytes).ToString();
        }

        for (var i = 6; i < 16; i++)
            bytes[i] = 0;

        return new IPAddress(bytes).ToString();
    }

    private static IPAddress Normalize(IPAddress address)
        => address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address;
}
