#!/bin/sh

set -eu

image="${1:?image reference is required}"
local_id="$(docker image inspect --format '{{.Id}}' "$image")"

image_fingerprint() {
  reference="$1"
  {
    docker image inspect --format '{{json .Config}}' "$reference"
    docker run --rm --entrypoint /bin/sh "$reference" \
      -c 'find /app -type f -exec sha256sum {} \; | sort'
  } | sha256sum | awk '{print $1}'
}

if docker pull "$image" >/dev/null 2>&1; then
  remote_id="$(docker image inspect --format '{{.Id}}' "$image")"
  if [ "$local_id" = "$remote_id" ]; then
    echo "Image already published with matching content: $image"
    exit 0
  fi

  local_fingerprint="$(image_fingerprint "$local_id")"
  remote_fingerprint="$(image_fingerprint "$remote_id")"
  if [ "$local_fingerprint" = "$remote_fingerprint" ]; then
    echo "Image already published with semantically matching content: $image"
    exit 0
  fi

  docker tag "$local_id" "$image"
  echo "Immutable image conflict: $image already exists with different content." >&2
  echo "Bump the service application version before publishing this image." >&2
  exit 1
fi

docker tag "$local_id" "$image"
docker push "$image"
