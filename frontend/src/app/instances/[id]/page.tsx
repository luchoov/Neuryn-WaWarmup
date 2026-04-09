import { InstanceDetailPage } from "@/components/instance-detail-page";

export default async function InstancePage({
  params,
}: {
  params: Promise<{ id: string }>;
}) {
  const { id } = await params;
  return <InstanceDetailPage instanceId={id} />;
}
