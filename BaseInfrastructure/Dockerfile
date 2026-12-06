FROM rabbitmq:3-management

COPY docker-entrypoint-custom.sh /usr/local/bin/docker-entrypoint-custom.sh

RUN chmod +x /usr/local/bin/docker-entrypoint-custom.sh

ENTRYPOINT ["/usr/local/bin/docker-entrypoint-custom.sh"]

CMD ["rabbitmq-server"]