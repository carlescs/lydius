/** A user in `GET /api/admin/users`. */
export interface UserSummary {
  readonly id: string;
  readonly userName: string;
  readonly displayName: string | null;
  readonly isAdmin: boolean;
  readonly createdAt: string;
  readonly lastSignInAt: string | null;
}

/** Body of `POST /api/admin/users`. */
export interface CreateUserRequest {
  readonly userName: string;
  readonly displayName: string | null;
  readonly password: string;
  readonly isAdmin: boolean;
}
