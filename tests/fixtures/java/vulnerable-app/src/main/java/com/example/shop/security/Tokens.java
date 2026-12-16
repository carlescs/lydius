package com.example.shop.security;

import java.security.MessageDigest;
import java.security.NoSuchAlgorithmException;
import java.security.SecureRandom;
import java.util.HexFormat;
import java.util.Random;
import javax.crypto.Cipher;
import javax.net.ssl.HostnameVerifier;
import javax.net.ssl.HttpsURLConnection;

public final class Tokens {
    private static final Random RANDOM = new Random();
    private static final SecureRandom SECURE_RANDOM = new SecureRandom();

    public static String resetToken() {
        return Long.toHexString(RANDOM.nextLong());
    }

    public static String sessionId() {
        byte[] bytes = new byte[32];
        SECURE_RANDOM.nextBytes(bytes);
        return HexFormat.of().formatHex(bytes);
    }

    public static byte[] fingerprint(byte[] data) throws NoSuchAlgorithmException {
        return MessageDigest.getInstance("MD5").digest(data);
    }

    public static byte[] checksum(byte[] data) throws NoSuchAlgorithmException {
        return MessageDigest.getInstance("SHA-256").digest(data);
    }

    public static Cipher legacyCipher() throws Exception {
        return Cipher.getInstance("DES/CBC/PKCS5Padding");
    }

    public static void trustEveryHost() {
        HostnameVerifier verifier = (host, session) -> true;
        HttpsURLConnection.setDefaultHostnameVerifier(verifier);
    }

    public static int jitter() {
        return RANDOM.nextInt(100);
    }

    public static String apiToken() {
        // lydius:allow fixture for the allow marker
        return Long.toString(RANDOM.nextLong());
    }
}
