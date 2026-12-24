#!/bin/sh

set -eu

# BusyBox ash supports pipefail on the runner image, but keep this helper
# compatible with shells that do not expose it.
if (set -o pipefail) 2>/dev/null; then
  set -o pipefail
fi

image_ref="${1:-}"
if [ -z "${image_ref}" ]; then
  echo "An image reference is required" >&2
  exit 2
fi

ssh_host="${DEPLOY_SERVER:-100.79.131.7}"
ssh_user="${DEPLOY_SSH_USER:-${DEPLOY_USER:-leader}}"
key_input="${SSH_PRIVATE_KEY:-${DEPLOY_SSH_KEY:-}}"

if [ -z "${key_input}" ]; then
  echo "SSH_PRIVATE_KEY or DEPLOY_SSH_KEY is required" >&2
  exit 1
fi

if ! command -v ssh >/dev/null 2>&1; then
  if ! command -v apk >/dev/null 2>&1; then
    echo "The build image has no SSH client or Alpine package manager" >&2
    exit 1
  fi
  apk add --no-cache openssh-client
fi

if ! command -v gzip >/dev/null 2>&1; then
  echo "gzip is required to transfer the image" >&2
  exit 1
fi

umask 077
key_path="${TMPDIR:-/tmp}/corevia-deploy-key.$$"
cleanup() {
  if [ "${key_path}" != "${key_input}" ]; then
    rm -f "${key_path}"
  fi
}
trap cleanup EXIT INT TERM

if [ -f "${key_input}" ]; then
  key_path="${key_input}"
else
  printf '%s\n' "${key_input}" > "${key_path}"
fi
chmod 600 "${key_path}"

echo "Loading ${image_ref} on ${ssh_user}@${ssh_host}..."
docker save "${image_ref}" \
  | gzip -c \
  | ssh -i "${key_path}" \
      -o BatchMode=yes \
      -o StrictHostKeyChecking=no \
      -o ConnectTimeout=20 \
      "${ssh_user}@${ssh_host}" \
      'gzip -dc | docker load'

echo "Image loaded on ${ssh_user}@${ssh_host}."
