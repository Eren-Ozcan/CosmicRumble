// WARNING: Do not modify! Generated file.

namespace UnityEngine.Purchasing.Security {
    public class GooglePlayTangle
    {
        private static byte[] data = System.Convert.FromBase64String("9rWWVrxqB60pKBspG7XbR6hygfF5HcJrfY6wt3XyFEtgNZL1SISFNgL3r/oP+UWCGzrp9UkbJfKwCWj3aPgEUOga9NdKnMRsVChIWiP2QRkBqCTON1RaDx4gGA3nEFWaPItOzfW3dGDA4TjJYJo4t62W7HVDi4k0xnT31Mb78P/ccL5wAfv39/fz9vXOk3TB1PR6MFt5i63+J25sXH04KOP9rQCZs8JOlEb4kxO1iBP4kMtyTRhENtJk0FWqBFRspQ7lpg+/pIt09/n2xnT3/PR09/f2aIhVn1jp7z4p9frfLTjv9CqdqjreuuX66AVu3LoFoq2w9YV/Cp2egG34cIbBhJ9wceoOMyBahTXb1uS8O4wYZvXyniANP7Wro/n/s/T19/b3");
        private static int[] order = new int[] { 8,4,2,13,11,9,8,8,10,9,11,11,13,13,14 };
        private static int key = 246;

        public static readonly bool IsPopulated = true;

        public static byte[] Data() {
        	if (IsPopulated == false)
        		return null;
            return Obfuscator.DeObfuscate(data, order, key);
        }
    }
}
