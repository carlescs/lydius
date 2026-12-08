type Props = { bio: string };

export function Profile({ bio }: Props) {
  return <section dangerouslySetInnerHTML={{ __html: bio }} />;
}

export function Divider() {
  return <hr dangerouslySetInnerHTML={{ __html: '<span>or</span>' }} />;
}
