// Package tokens makes and checks session tokens.
package tokens

import (
	"crypto/des"
	"crypto/md5"
	"crypto/rand"
	"crypto/sha256"
	"crypto/tls"
	"encoding/hex"
	mathrand "math/rand"
	"time"
)

func SessionToken() int64 {
	token := mathrand.Int63()
	return token
}

func SafeSessionToken() string {
	return rand.Text()
}

func Jitter() time.Duration {
	return time.Duration(mathrand.Intn(100)) * time.Millisecond
}

func Digest(text string) string {
	sum := md5.Sum([]byte(text))
	return hex.EncodeToString(sum[:])
}

func SafeDigest(text string) string {
	sum := sha256.Sum256([]byte(text))
	return hex.EncodeToString(sum[:])
}

func CacheKey(text string) [16]byte {
	// lydius:allow only names a cache entry
	return md5.Sum([]byte(text))
}

func Encrypt(key, block []byte) error {
	cipher, err := des.NewCipher(key)
	if err != nil {
		return err
	}
	cipher.Encrypt(block, block)
	return nil
}

func Client() *tls.Config {
	return &tls.Config{InsecureSkipVerify: true, MinVersion: tls.VersionTLS12}
}
