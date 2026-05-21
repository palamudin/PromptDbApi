# Relation Discovery Fixture Pack

These CSVs are synthetic examples for the multi-dataset relation-discovery flow.

Expected obvious relations:

- `customers.customer_id` -> `orders.customer_id`
- `customers.customer_id` -> `shipments.customer_id`
- `customers.customer_id` -> `support_tickets.customer_id`
- `orders.order_id` -> `shipments.order_id`

The next relation tool should combine deterministic matching, type/cardinality checks, and LLM-generated explanations before proposing joins.
