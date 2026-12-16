package com.example.shop.web;

import java.io.IOException;
import java.nio.file.Files;
import java.nio.file.Path;
import java.nio.file.Paths;
import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.RequestParam;
import org.springframework.web.client.RestTemplate;

public class FileController {
    private final Path uploads = Paths.get("/srv/uploads");
    private final RestTemplate rest = new RestTemplate();

    @GetMapping("/files")
    public byte[] download(@RequestParam String name) throws IOException {
        return Files.readAllBytes(uploads.resolve(name));
    }

    @GetMapping("/files/safe")
    public byte[] downloadSafely(@RequestParam String name) throws IOException {
        Path file = uploads.resolve(name).normalize();
        if (!file.startsWith(uploads)) {
            throw new IllegalArgumentException("outside the uploads folder");
        }
        return Files.readAllBytes(file);
    }

    @GetMapping("/preview")
    public String preview(@RequestParam String url) {
        return rest.getForObject(url, String.class);
    }

    @GetMapping("/users")
    public String user(@RequestParam String id) {
        return rest.getForObject("https://directory.example.com/users/" + id, String.class);
    }
}
