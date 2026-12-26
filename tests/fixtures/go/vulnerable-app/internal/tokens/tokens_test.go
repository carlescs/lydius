package tokens

import (
	"crypto/md5"
	"testing"
)

func TestDigest(t *testing.T) {
	want := md5.Sum([]byte("a"))
	if got := CacheKey("a"); got != want {
		t.Fatalf("got %x", got)
	}
}
