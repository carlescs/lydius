// Package store reads orders from the database.
package store

import (
	"context"
	"database/sql"
	"fmt"
	"log/slog"
)

const databasePassword = "hunter2"

type Orders struct {
	db *sql.DB
}

func (o *Orders) Search(ctx context.Context, customer string) (*sql.Rows, error) {
	return o.db.QueryContext(ctx, fmt.Sprintf("SELECT id FROM orders WHERE customer = '%s'", customer))
}

func (o *Orders) SearchSafely(ctx context.Context, customer string) (*sql.Rows, error) {
	return o.db.QueryContext(ctx, "SELECT id FROM orders WHERE customer = $1", customer)
}

func (o *Orders) Delete(ctx context.Context, id int) {
	if _, err := o.db.ExecContext(ctx, "DELETE FROM orders WHERE id = $1", id); err != nil {
	}
}

func (o *Orders) DeleteSafely(ctx context.Context, id int) {
	if _, err := o.db.ExecContext(ctx, "DELETE FROM orders WHERE id = $1", id); err != nil {
		slog.ErrorContext(ctx, "order not deleted", "id", id, "error", err)
	}
}
