#!/bin/bash
set -e

export RABBITMQ_DEFAULT_USER="$(cat /run/secrets/rabbitmq_user_name)"
export RABBITMQ_DEFAULT_PASS="$(cat /run/secrets/rabbitmq_password)"

exec docker-entrypoint.sh "$@"