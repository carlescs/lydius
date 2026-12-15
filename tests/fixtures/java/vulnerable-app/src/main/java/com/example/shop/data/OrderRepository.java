package com.example.shop.data;

import java.sql.Connection;
import java.sql.PreparedStatement;
import java.sql.ResultSet;
import java.sql.SQLException;
import java.sql.Statement;

public class OrderRepository {
    private static final String DB_PASSWORD = "hunter2";

    private final Connection connection;

    public OrderRepository(Connection connection) {
        this.connection = connection;
    }

    public ResultSet findByCustomer(String customer) throws SQLException {
        Statement statement = connection.createStatement();
        return statement.executeQuery("SELECT * FROM orders WHERE customer = '" + customer + "'");
    }

    public ResultSet findById(long id) throws SQLException {
        PreparedStatement statement = connection.prepareStatement("SELECT * FROM orders WHERE id = ?");
        statement.setLong(1, id);
        return statement.executeQuery();
    }

    public void close() {
        try {
            connection.close();
        } catch (SQLException e) {
        }
    }
}
