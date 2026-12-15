package com.example.shop.web;

import java.io.IOException;
import java.io.InputStream;
import java.io.ObjectInputStream;
import javax.xml.parsers.DocumentBuilderFactory;
import org.w3c.dom.Document;

public class ReportController {
    public Process export(String format) throws IOException {
        return Runtime.getRuntime().exec("report-tool --format " + format);
    }

    public Process exportSafely(String format) throws IOException {
        return new ProcessBuilder("report-tool", "--format", format).start();
    }

    public Object restore(InputStream body) throws IOException, ClassNotFoundException {
        ObjectInputStream input = new ObjectInputStream(body);
        return input.readObject();
    }

    public Document parse(InputStream body) throws Exception {
        return DocumentBuilderFactory.newInstance().newDocumentBuilder().parse(body);
    }

    public Document parseSafely(InputStream body) throws Exception {
        DocumentBuilderFactory factory = DocumentBuilderFactory.newInstance();
        factory.setFeature("http://apache.org/xml/features/disallow-doctype-decl", true);
        return factory.newDocumentBuilder().parse(body);
    }
}
